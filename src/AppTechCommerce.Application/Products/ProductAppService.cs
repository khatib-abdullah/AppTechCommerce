using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.Permissions;
using AppTechCommerce.ProductImports;
using AppTechCommerce.Products.Dtos;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using System.IO;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BlobStoring;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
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

    public ProductAppService(
        IProductRepository productRepository,
        ProductManager productManager,
        IRepository<ProductImportJob, Guid> importJobRepository,
        IProductImportErrorRepository importErrorRepository,
        IBackgroundJobManager backgroundJobManager,
        IBlobContainer<CsvImportContainer> blobContainer,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _productRepository = productRepository;
        _productManager = productManager;
        _importJobRepository = importJobRepository;
        _importErrorRepository = importErrorRepository;
        _backgroundJobManager = backgroundJobManager;
        _blobContainer = blobContainer;
        _unitOfWorkManager = unitOfWorkManager;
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
        return ObjectMapper.Map<Product, ProductDto>(product);
    }

    [Authorize(AppTechCommercePermissions.Products.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await _productRepository.DeleteAsync(id);
    }

    [Authorize(AppTechCommercePermissions.Products.Default)]
    public virtual async Task<ProductImportJobStatusDto> GetImportJobAsync(Guid jobId)
    {
        var job = await _importJobRepository.GetAsync(jobId);
        var errors = await _importErrorRepository.GetByJobIdAsync(jobId);

        return new ProductImportJobStatusDto
        {
            JobId        = job.Id,
            FileName     = job.FileName,
            Status       = job.Status,
            TotalLines   = job.TotalLines,
            SuccessCount = job.SuccessCount,
            FailureCount = errors.Count,
            CompletedAt  = job.CompletedAt,
            Errors       = errors.Select(e => new ImportJobErrorDto
            {
                LineNumber   = e.LineNumber,
                RawLine      = e.RawLine,
                ErrorMessage = e.ErrorMessage
            }).ToList()
        };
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
