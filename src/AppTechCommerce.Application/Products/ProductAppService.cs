using System;
using System.Collections.Generic;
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
using Volo.Abp.DistributedLocking;
using Volo.Abp.Uow;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;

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
    private readonly IDistributedCache<ProductAutocompleteCacheItem> _autocompleteCache;
    private readonly IMemoryCache _memoryCache;
    private readonly IAbpDistributedLock _distributedLock;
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
        IDistributedCache<ProductAutocompleteCacheItem> autocompleteCache,
        IMemoryCache memoryCache,
        IAbpDistributedLock distributedLock,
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
        _autocompleteCache = autocompleteCache;
        _memoryCache = memoryCache;
        _distributedLock = distributedLock;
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

    public virtual async Task<List<ProductAutocompleteItemDto>> AutocompleteAsync(string term)
    {
        var minLengthStr = await _settingProvider.GetOrNullAsync(AppTechCommerceSettings.Autocomplete.MinTermLength);
        var minLength = int.TryParse(minLengthStr, out var parsed) ? parsed : 3;

        if (term.Length < minLength)
            throw new UserFriendlyException($"Search term must be at least {minLength} characters.");

        var cacheKey = $"autocomplete:{term.ToLowerInvariant()}";

        // L1: in-process memory cache (5s TTL).
        // Each API instance absorbs its own hot-key traffic without touching Redis.
        if (_memoryCache.TryGetValue(cacheKey, out List<ProductAutocompleteItemDto>? l1))
            return l1!;

        // L2: distributed cache / Redis (30s TTL).
        var l2 = await _autocompleteCache.GetAsync(cacheKey);
        if (l2 != null)
        {
            _memoryCache.Set(cacheKey, l2.Items, TimeSpan.FromSeconds(5));
            return l2.Items;
        }

        // Distributed lock: at most one request per term rebuilds the cache.
        // Default implementation is LocalAbpDistributedLock (in-process SemaphoreSlim).
        // For true cross-instance locking, register an IDistributedLockProvider backed by
        // DistributedLock.Redis (Medallion.Threading) — no code change required here.
        // Timeout of 2s: if the lock holder doesn't finish in time, the waiter falls through to L2
        // re-check and, if still empty, does its own DB query as a safety net.
        await using var handle = await _distributedLock.TryAcquireAsync(
            $"lock:{cacheKey}", timeout: TimeSpan.FromSeconds(2));

        // Double-check L2 regardless of whether we acquired or timed out.
        // If acquired: another waiter may have populated it before us.
        // If timed out: the lock holder likely already populated it.
        var l2Recheck = await _autocompleteCache.GetAsync(cacheKey);
        if (l2Recheck != null)
        {
            _memoryCache.Set(cacheKey, l2Recheck.Items, TimeSpan.FromSeconds(5));
            return l2Recheck.Items;
        }

        var products = await _productRepository.SearchByNameAsync(term);
        var items = products
            .Select(p => new ProductAutocompleteItemDto
            {
                Id    = p.Id,
                Name  = p.Name,
                Sku   = p.Sku,
                Price = p.Price
            })
            .ToList();

        await _autocompleteCache.SetAsync(
            cacheKey,
            new ProductAutocompleteCacheItem { Items = items },
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30) });

        _memoryCache.Set(cacheKey, items, TimeSpan.FromSeconds(5));
        return items;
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
