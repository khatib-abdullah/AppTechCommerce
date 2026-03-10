using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.Localization;
using AppTechCommerce.Products;
using Microsoft.Extensions.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace AppTechCommerce.ProductImports;

public class ProductImportProcessor : ITransientDependency
{
    private const int BatchSize = 500;

    private readonly IProductRepository _productRepository;
    private readonly ProductManager _productManager;
    private readonly IRepository<ProductImportError, Guid> _errorRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IStringLocalizer<AppTechCommerceResource> _localizer;

    public ProductImportProcessor(
        IProductRepository productRepository,
        ProductManager productManager,
        IRepository<ProductImportError, Guid> errorRepository,
        IUnitOfWorkManager unitOfWorkManager,
        IGuidGenerator guidGenerator,
        IStringLocalizer<AppTechCommerceResource> localizer)
    {
        _productRepository = productRepository;
        _productManager = productManager;
        _errorRepository = errorRepository;
        _unitOfWorkManager = unitOfWorkManager;
        _guidGenerator = guidGenerator;
        _localizer = localizer;
    }

    public async Task<ImportResult> ProcessAsync(
        Stream csvStream, Guid jobId, CancellationToken cancellationToken = default)
    {
        int totalLines = 0, successCount = 0, failureCount = 0;

        // Phase 1: parse — no DB, collect valid rows and record parse/validation errors
        var validRows = new List<ParsedRow>();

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

            validRows.Add(new ParsedRow(lineNumber, line, name, price, stock, sku, description));
        }

        // Phase 2: batch insert — chunks of BatchSize, with per-row fallback on failure
        foreach (var chunk in validRows.Chunk(BatchSize))
        {
            var (chunkSuccess, chunkFailure) = await InsertChunkAsync(jobId, chunk);
            successCount += chunkSuccess;
            failureCount += chunkFailure;
        }

        return new ImportResult(totalLines, successCount, failureCount);
    }

    private async Task<(int Successes, int Failures)> InsertChunkAsync(Guid jobId, ParsedRow[] chunk)
    {
        int successes = 0, failures = 0;
        var products     = new List<(ParsedRow Row, Product Product)>();
        var domainErrors = new List<(ParsedRow Row, string Error)>();

        try
        {
            using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

            foreach (var row in chunk)
            {
                try
                {
                    var product = await _productManager.CreateAsync(
                        row.Name, row.Price, row.Stock, row.Sku, row.Description);
                    products.Add((row, product));
                }
                catch (Exception ex)
                {
                    domainErrors.Add((row, ex.Message));
                }
            }

            if (products.Count > 0)
                await _productRepository.InsertManyAsync(products.Select(p => p.Product));

            await uow.CompleteAsync();
            successes = products.Count;
        }
        catch
        {
            // InsertMany failed (e.g. within-chunk duplicate SKU) — retry every row individually
            successes = 0;
            failures  = 0;

            foreach (var row in chunk)
            {
                try
                {
                    using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
                    var product = await _productManager.CreateAsync(
                        row.Name, row.Price, row.Stock, row.Sku, row.Description);
                    await _productRepository.InsertAsync(product);
                    await uow.CompleteAsync();
                    successes++;
                }
                catch (Exception ex)
                {
                    await RecordErrorAsync(jobId, row.LineNumber, row.RawLine, ex.Message);
                    failures++;
                }
            }

            return (successes, failures);
        }

        // Record per-row domain errors from the batch attempt (e.g. duplicate SKU in DB)
        foreach (var (row, error) in domainErrors)
        {
            await RecordErrorAsync(jobId, row.LineNumber, row.RawLine, error);
            failures++;
        }

        return (successes, failures);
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
