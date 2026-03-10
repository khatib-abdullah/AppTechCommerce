using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AppTechCommerce.Permissions;
using AppTechCommerce.Products.Dtos;
using AppTechCommerce.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Caching;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Settings;

namespace AppTechCommerce.Products;

[RemoteService(IsEnabled = false)]
[Authorize(AppTechCommercePermissions.Products.Default)]
public class ProductAppService : AppTechCommerceAppService, IProductAppService
{
    private const int    AutocompleteL1TtlSeconds       = 5;
    private const int    AutocompleteL2TtlSeconds       = 30;
    private const int    AutocompleteLockTimeoutSeconds  = 2;
    private const string AutocompleteCacheKeyPrefix      = "autocomplete:";
    private const string AutocompleteLockKeyPrefix       = "lock:autocomplete:";
    private const string AutocompleteVersionL1Key        = "autocomplete:version";
    private const string AutocompleteVersionRedisKey     = "v";

    private readonly IProductRepository _productRepository;
    private readonly ProductManager _productManager;
    private readonly IDistributedCache<ProductSkuCacheItem> _skuCache;
    private readonly IDistributedCache<ProductAutocompleteCacheItem> _autocompleteCache;
    private readonly IDistributedCache<AutocompleteVersionCacheItem> _versionCache;
    private readonly IMemoryCache _memoryCache;
    private readonly IAbpDistributedLock _distributedLock;
    private readonly ISettingProvider _settingProvider;

    public ProductAppService(
        IProductRepository productRepository,
        ProductManager productManager,
        IDistributedCache<ProductSkuCacheItem> skuCache,
        IDistributedCache<ProductAutocompleteCacheItem> autocompleteCache,
        IDistributedCache<AutocompleteVersionCacheItem> versionCache,
        IMemoryCache memoryCache,
        IAbpDistributedLock distributedLock,
        ISettingProvider settingProvider)
    {
        _productRepository = productRepository;
        _productManager    = productManager;
        _skuCache          = skuCache;
        _autocompleteCache = autocompleteCache;
        _versionCache      = versionCache;
        _memoryCache       = memoryCache;
        _distributedLock   = distributedLock;
        _settingProvider   = settingProvider;
    }

    public virtual async Task<ProductDto> GetAsync(Guid id)
    {
        var product = await _productRepository.GetAsync(id);
        return ObjectMapper.Map<Product, ProductDto>(product);
    }

    public virtual async Task<PagedResultDto<ProductDto>> GetListAsync(GetProductsInput input)
    {
        var totalCount = await _productRepository.GetCountAsync();
        var products   = await _productRepository.GetPagedListAsync(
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
        await BumpAutocompleteVersionAsync();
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
        await BumpAutocompleteVersionAsync();
        return ObjectMapper.Map<Product, ProductDto>(product);
    }

    [Authorize(AppTechCommercePermissions.Products.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await _productRepository.DeleteAsync(id);
        await _skuCache.RemoveAsync(ProductSkuCacheItem.CacheKey);
        await BumpAutocompleteVersionAsync();
    }

    public virtual async Task<List<ProductAutocompleteItemDto>> AutocompleteAsync(string term)
    {
        var minLengthStr = await _settingProvider.GetOrNullAsync(AppTechCommerceSettings.Autocomplete.MinTermLength);
        var minLength    = int.TryParse(minLengthStr, out var parsed) ? parsed : 3;

        if (term.Length < minLength)
            throw new UserFriendlyException($"Search term must be at least {minLength} characters.");

        var normalizedTerm = term.ToLowerInvariant();
        var version        = await GetAutocompleteVersionAsync();
        var cacheKey       = $"{AutocompleteCacheKeyPrefix}{version}:{normalizedTerm}";
        var lockKey        = $"{AutocompleteLockKeyPrefix}{version}:{normalizedTerm}";

        // L1: in-process memory cache (AutocompleteL1TtlSeconds TTL).
        // Each API instance absorbs its own hot-key traffic without touching Redis.
        if (_memoryCache.TryGetValue(cacheKey, out List<ProductAutocompleteItemDto>? cachedInMemory))
            return cachedInMemory!;

        // L2: distributed cache / Redis (AutocompleteL2TtlSeconds TTL).
        var cachedInRedis = await _autocompleteCache.GetAsync(cacheKey);
        if (cachedInRedis != null)
        {
            _memoryCache.Set(cacheKey, cachedInRedis.Items, TimeSpan.FromSeconds(AutocompleteL1TtlSeconds));
            return cachedInRedis.Items;
        }

        // Distributed lock: at most one request per term rebuilds the cache.
        // Default implementation is LocalAbpDistributedLock (in-process SemaphoreSlim).
        // For true cross-instance locking, register an IDistributedLockProvider backed by
        // DistributedLock.Redis (Medallion.Threading) — no code change required here.
        // Timeout: if the lock holder doesn't finish in time, the waiter falls through to the
        // L2 re-check and, if still empty, does its own DB query as a safety net.
        await using var handle = await _distributedLock.TryAcquireAsync(
            lockKey, timeout: TimeSpan.FromSeconds(AutocompleteLockTimeoutSeconds));

        // Double-check L2 regardless of whether we acquired or timed out.
        // If acquired: another waiter may have populated it before us.
        // If timed out: the lock holder likely already populated it.
        var recheckInRedis = await _autocompleteCache.GetAsync(cacheKey);
        if (recheckInRedis != null)
        {
            _memoryCache.Set(cacheKey, recheckInRedis.Items, TimeSpan.FromSeconds(AutocompleteL1TtlSeconds));
            return recheckInRedis.Items;
        }

        var products = await _productRepository.SearchByNameAsync(term);
        var items    = products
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
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(AutocompleteL2TtlSeconds)
            });

        _memoryCache.Set(cacheKey, items, TimeSpan.FromSeconds(AutocompleteL1TtlSeconds));
        return items;
    }

    private async Task<long> GetAutocompleteVersionAsync()
    {
        if (_memoryCache.TryGetValue(AutocompleteVersionL1Key, out long v))
            return v;

        var cached = await _versionCache.GetAsync(AutocompleteVersionRedisKey);
        var version = cached?.Value ?? 0L;
        _memoryCache.Set(AutocompleteVersionL1Key, version, TimeSpan.FromSeconds(AutocompleteL1TtlSeconds));
        return version;
    }

    private async Task BumpAutocompleteVersionAsync()
    {
        var cached = await _versionCache.GetAsync(AutocompleteVersionRedisKey);
        var next   = (cached?.Value ?? 0L) + 1;
        await _versionCache.SetAsync(
            AutocompleteVersionRedisKey,
            new AutocompleteVersionCacheItem { Value = next });
        _memoryCache.Remove(AutocompleteVersionL1Key);
    }
}
