using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.Localization;
using AppTechCommerce.Products;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Localization;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace AppTechCommerce.ProductImports;

public class ProductImportProcessor : ITransientDependency
{
    private const int BatchSize = 500;
    private const int MaxParallelChunks = 4;


    private readonly IProductRepository _productRepository;
    private readonly ProductManager _productManager;
    private readonly IProductImportErrorRepository _errorRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IStringLocalizer<AppTechCommerceResource> _localizer;
    private readonly IDistributedCache<ProductSkuCacheItem> _skuCache;

    public ProductImportProcessor(
        IProductRepository productRepository,
        ProductManager productManager,
        IProductImportErrorRepository errorRepository,
        IUnitOfWorkManager unitOfWorkManager,
        IGuidGenerator guidGenerator,
        IStringLocalizer<AppTechCommerceResource> localizer,
        IDistributedCache<ProductSkuCacheItem> skuCache)
    {
        _productRepository = productRepository;
        _productManager = productManager;
        _errorRepository = errorRepository;
        _unitOfWorkManager = unitOfWorkManager;
        _guidGenerator = guidGenerator;
        _localizer = localizer;
        _skuCache = skuCache;
    }

    public async Task<ImportResult> ProcessAsync(
        Stream csvStream, Guid jobId, CancellationToken cancellationToken = default)
    {
        // Phase 1: parse + within-file dedup — no DB access
        int totalLines = 0, failureCount = 0;
        var validRows = new List<ParsedRow>();
        var seenSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        using var reader = new StreamReader(csvStream);
        string? line;
        int lineNumber = 0;

        while ((line = await reader.ReadLineAsync(cancellationToken)) != null)
        {
            lineNumber++;
            if (lineNumber == 1) continue; // skip header
            totalLines++;

            var fields = line.Split(',');
            if (fields.Length < 4)
            {
                await RecordErrorAsync(jobId, lineNumber, line, "Insufficient columns");
                failureCount++;
                continue;
            }

            var name        = fields[0].Trim();
            var sku         = fields[1].Trim();
            var priceRaw    = fields[2].Trim();
            var stockRaw    = fields[3].Trim();
            var description = fields.Length > 4 ? fields[4].Trim() : null;

            if (!decimal.TryParse(priceRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var price)
                || !int.TryParse(stockRaw, out var stock))
            {
                await RecordErrorAsync(jobId, lineNumber, line, "Invalid numeric value");
                failureCount++;
                continue;
            }

            var validationErrors = ProductValidator.ValidateAll(name, price, stock, sku, description);
            if (validationErrors.Count > 0)
            {
                var message = string.Join("; ", validationErrors.Select(LocalizeError));
                await RecordErrorAsync(jobId, lineNumber, line, message);
                failureCount++;
                continue;
            }

            if (!seenSkus.Add(sku))
            {
                await RecordErrorAsync(jobId, lineNumber, line, $"Duplicate SKU in file: {sku}");
                failureCount++;
                continue;
            }

            validRows.Add(new ParsedRow(lineNumber, line, name, price, stock, sku, description));
        }

        if (validRows.Count == 0)
            return new ImportResult(totalLines, 0, failureCount);

        // Phase 2: load SKU set from distributed cache; DB is the cache-miss factory
        var cacheItem = await _skuCache.GetOrAddAsync(
            ProductSkuCacheItem.CacheKey,
            async () => new ProductSkuCacheItem
            {
                Skus = (await _productRepository.GetAllSkusAsync(cancellationToken)).ToList()
            },
            () => new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
            },
            token: cancellationToken);

        var existingSkus = new HashSet<string>(
            cacheItem?.Skus ?? [], StringComparer.OrdinalIgnoreCase);

        var toInsert = new List<ParsedRow>(validRows.Count);
        foreach (var row in validRows)
        {
            if (existingSkus.Contains(row.Sku))
            {
                await RecordErrorAsync(jobId, row.LineNumber, row.RawLine,
                    $"SKU '{row.Sku}' already exists");
                failureCount++;
            }
            else
            {
                toInsert.Add(row);
            }
        }

        if (toInsert.Count == 0)
            return new ImportResult(totalLines, 0, failureCount);

        // Phase 3: parallel chunk inserts — all SKUs are known-unique at this point
        var successBag = new ConcurrentBag<int>();
        var failBag    = new ConcurrentBag<int>();
        var semaphore  = new SemaphoreSlim(MaxParallelChunks, MaxParallelChunks);

        var tasks = toInsert.Chunk(BatchSize).Select(async chunk =>
        {
            await semaphore.WaitAsync(cancellationToken);
            try
            {
                var (s, f) = await InsertChunkAsync(jobId, chunk);
                successBag.Add(s);
                failBag.Add(f);
            }
            finally
            {
                semaphore.Release();
            }
        });

        await Task.WhenAll(tasks);

        // Invalidate so subsequent imports see the freshly inserted SKUs
        if (successBag.Sum() > 0)
            await _skuCache.RemoveAsync(ProductSkuCacheItem.CacheKey);

        return new ImportResult(totalLines, successBag.Sum(), failureCount + failBag.Sum());
    }

    private async Task<(int Successes, int Failures)> InsertChunkAsync(Guid jobId, ParsedRow[] chunk)
    {
        Exception? insertError = null;
        int count = 0;

        try
        {
            using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            var products = chunk
                .Select(row => _productManager.CreateForBulk(
                    row.Name, row.Price, row.Stock, row.Sku, row.Description))
                .ToList();
            count = products.Count;
            await _productRepository.InsertManyAsync(products);
            await uow.CompleteAsync();
            return (count, 0);
        }
        catch (Exception ex)
        {
            insertError = ex;
        }

        // Unexpected failure — record errors in a fresh UoW so they don't share
        // a DbContext with other parallel chunks
        using var errorUow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        foreach (var row in chunk)
            await RecordErrorAsync(jobId, row.LineNumber, row.RawLine, insertError.Message);
        await errorUow.CompleteAsync();

        return (0, chunk.Length);
    }

    private async Task RecordErrorAsync(Guid jobId, int line, string raw, string msg)
    {
        await _errorRepository.InsertAsync(
            new ProductImportError(_guidGenerator.Create(), jobId, line, raw, msg),
            autoSave: true);
    }

    private string LocalizeError(ProductValidationError error)
    {
        var template = _localizer[error.Code].Value;
        if (error.Data is null) return template;

        foreach (var (key, value) in error.Data)
            template = template.Replace($"{{{key}}}", value.ToString() ?? string.Empty);

        return template;
    }

    private record ParsedRow(
        int LineNumber, string RawLine,
        string Name, decimal Price, int Stock, string Sku, string? Description);
}

public record ImportResult(int TotalLines, int SuccessCount, int FailureCount);
