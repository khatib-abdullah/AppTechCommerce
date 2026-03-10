using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.Permissions;
using AppTechCommerce.ProductImports;
using AppTechCommerce.Settings;
using AppTechCommerce.Products.Dtos;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BlobStoring;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Settings;
using Volo.Abp.Uow;

namespace AppTechCommerce.Products;

[RemoteService(IsEnabled = false)]
[ExposeServices(typeof(IProductAppService), typeof(IProductImportAppService))]
[Authorize(AppTechCommercePermissions.Products.Default)]
public class ProductAppService : AppTechCommerceAppService, IProductAppService, IProductImportAppService
{
    private readonly IProductRepository _productRepository;
    private readonly ProductManager _productManager;
    private readonly IRepository<ProductImportJob, Guid> _importJobRepository;
    private readonly IProductImportErrorRepository _importErrorRepository;
    private readonly IBackgroundJobManager _backgroundJobManager;
    private readonly IBlobContainer<CsvImportContainer> _blobContainer;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IDistributedCache<ProductSkuCacheItem> _skuCache;
    private readonly GoogleDriveDownloader _googleDriveDownloader;
    private readonly ISettingProvider _settingProvider;

    public ProductAppService(
        IProductRepository productRepository,
        ProductManager productManager,
        IRepository<ProductImportJob, Guid> importJobRepository,
        IProductImportErrorRepository importErrorRepository,
        IBackgroundJobManager backgroundJobManager,
        IBlobContainer<CsvImportContainer> blobContainer,
        IUnitOfWorkManager unitOfWorkManager,
        IDistributedCache<ProductSkuCacheItem> skuCache,
        GoogleDriveDownloader googleDriveDownloader,
        ISettingProvider settingProvider)
    {
        _productRepository = productRepository;
        _productManager = productManager;
        _importJobRepository = importJobRepository;
        _importErrorRepository = importErrorRepository;
        _backgroundJobManager = backgroundJobManager;
        _blobContainer = blobContainer;
        _unitOfWorkManager = unitOfWorkManager;
        _skuCache = skuCache;
        _googleDriveDownloader = googleDriveDownloader;
        _settingProvider = settingProvider;
    }

    public virtual async Task<ProductDto> GetAsync(Guid id)
    {
        var product = await _productRepository.GetAsync(id);
        return ObjectMapper.Map<Product, ProductDto>(product);
    }

    public virtual async Task<PagedResultDto<ProductDto>> GetListAsync(GetProductsInput input)
    {
        var totalCount = await _productRepository.GetCountAsync();
        var products = await _productRepository.GetPagedListAsync(
            input.SkipCount,
            input.MaxResultCount,
            input.Sorting ?? nameof(Product.Name)
        );

        return new PagedResultDto<ProductDto>(
            totalCount,
            products.Select(p => ObjectMapper.Map<Product, ProductDto>(p)).ToList()
        );
    }

    [Authorize(AppTechCommercePermissions.Products.Create)]
    public virtual async Task<ProductDto> CreateAsync(CreateProductDto input)
    {
        var product = await _productManager.CreateAsync(
            input.Name,
            input.Price,
            input.StockQuantity,
            input.Sku,
            input.Description
        );

        await _productRepository.InsertAsync(product);
        await _skuCache.RemoveAsync(ProductSkuCacheItem.CacheKey);
        return ObjectMapper.Map<Product, ProductDto>(product);
    }

    [Authorize(AppTechCommercePermissions.Products.Edit)]
    public virtual async Task<ProductDto> UpdateAsync(Guid id, UpdateProductDto input)
    {
        var product = await _productRepository.GetAsync(id);

        await _productManager.UpdateAsync(
            product,
            input.Name,
            input.Description,
            input.Price,
            input.StockQuantity,
            input.Sku
        );

        await _productRepository.UpdateAsync(product);
        await _skuCache.RemoveAsync(ProductSkuCacheItem.CacheKey);
        return ObjectMapper.Map<Product, ProductDto>(product);
    }

    [Authorize(AppTechCommercePermissions.Products.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await _productRepository.DeleteAsync(id);
        await _skuCache.RemoveAsync(ProductSkuCacheItem.CacheKey);
    }

    [Authorize(AppTechCommercePermissions.Products.Default)]
    public virtual async Task<ProductImportJobStatusDto> GetImportJobAsync(Guid jobId)
    {
        var job = await _importJobRepository.GetAsync(jobId);

        return new ProductImportJobStatusDto
        {
            JobId        = job.Id,
            FileName     = job.FileName,
            Status       = job.Status,
            TotalLines   = job.TotalLines,
            SuccessCount = job.SuccessCount,
            FailureCount = job.FailureCount,
            CompletedAt  = job.CompletedAt
        };
    }

    [Authorize(AppTechCommercePermissions.Products.Default)]
    public virtual async Task<PagedResultDto<ImportJobErrorDto>> GetImportJobErrorsAsync(
        Guid jobId, PagedResultRequestDto input)
    {
        var job = await _importJobRepository.GetAsync(jobId);
        var errors = await _importErrorRepository.GetPagedByJobIdAsync(
            jobId, input.SkipCount, input.MaxResultCount);

        return new PagedResultDto<ImportJobErrorDto>(
            job.FailureCount,
            errors.Select(e => new ImportJobErrorDto
            {
                JobId        = e.JobId,
                LineNumber   = e.LineNumber,
                RawLine      = e.RawLine,
                ErrorMessage = e.ErrorMessage
            }).ToList()
        );
    }

    [Authorize(AppTechCommercePermissions.Products.Create)]
    public virtual async Task<ProductImportCsvResultDto> ImportFromGoogleDriveAsync(
        ImportFromGoogleDriveInput input,
        string? userId,
        CancellationToken cancellationToken = default)
    {
        var (csvBytes, fileName) = await _googleDriveDownloader.DownloadAsync(
            input.FileIdOrUrl, cancellationToken);

        var maxSizeStr = await _settingProvider.GetOrNullAsync(AppTechCommerceSettings.ProductImport.MaxFileSizeBytes);
        var maxSize = long.TryParse(maxSizeStr, out var parsed) ? parsed : 1L * 1024 * 1024 * 1024;

        if (csvBytes.Length > maxSize)
            throw new BusinessException(AppTechCommerceDomainErrorCodes.ProductImportFileTooLarge)
                .WithData("FileSize", csvBytes.Length)
                .WithData("MaxSize", maxSize);

        return await ImportCsvAsync(csvBytes, fileName, userId, cancellationToken);
    }

    [Authorize(AppTechCommercePermissions.Products.Create)]
    public virtual async Task<ProductImportCsvResultDto> ImportCsvAsync(
        byte[] csvBytes,
        string fileName,
        string? userId,
        CancellationToken cancellationToken = default)
    {
        var jobId = GuidGenerator.Create();
        var blobName = jobId.ToString();

        using var blobStream = new MemoryStream(csvBytes);
        await _blobContainer.SaveAsync(blobName, blobStream, overrideExisting: true);

        var job = new ProductImportJob(jobId, fileName, blobName, userId);
        await _importJobRepository.InsertAsync(job, autoSave: true, cancellationToken: cancellationToken);

        _unitOfWorkManager.Current?.OnCompleted(async () =>
            await _backgroundJobManager.EnqueueAsync(new ProductImportJobArgs { JobId = job.Id }));

        return new ProductImportCsvResultDto { JobId = job.Id };
    }
}
