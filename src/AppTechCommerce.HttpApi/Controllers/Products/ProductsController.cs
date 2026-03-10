using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.ProductImports;
using AppTechCommerce.Products;
using AppTechCommerce.Products.Dtos;
using AppTechCommerce.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Settings;

namespace AppTechCommerce.Controllers.Products;

[Area("app")]
[Route("api/app/products")]
public class ProductsController : AppTechCommerceController, IProductAppService
{
    private readonly IProductAppService _productAppService;
    private readonly IProductImportAppService _importAppService;
    private readonly ISettingProvider _settingProvider;

    public ProductsController(
        IProductAppService productAppService,
        IProductImportAppService importAppService,
        ISettingProvider settingProvider)
    {
        _productAppService = productAppService;
        _importAppService = importAppService;
        _settingProvider = settingProvider;
    }

    [HttpGet("{id}")]
    public virtual Task<ProductDto> GetAsync(Guid id)
        => _productAppService.GetAsync(id);

    [HttpGet]
    public virtual Task<PagedResultDto<ProductDto>> GetListAsync(GetProductsInput input)
        => _productAppService.GetListAsync(input);

    [HttpPost]
    public virtual Task<ProductDto> CreateAsync(CreateProductDto input)
        => _productAppService.CreateAsync(input);

    [HttpPut("{id}")]
    public virtual Task<ProductDto> UpdateAsync(Guid id, UpdateProductDto input)
        => _productAppService.UpdateAsync(id, input);

    [HttpDelete("{id}")]
    public virtual Task DeleteAsync(Guid id)
        => _productAppService.DeleteAsync(id);

    [HttpGet("autocomplete")]
    [EnableRateLimiting("autocomplete")]
    public virtual Task<List<ProductAutocompleteItemDto>> AutocompleteAsync([FromQuery] string term)
        => _productAppService.AutocompleteAsync(term);

    [HttpGet("import-jobs/{jobId}")]
    public virtual Task<ProductImportJobStatusDto> GetImportJobAsync(Guid jobId)
        => _importAppService.GetImportJobAsync(jobId);

    [HttpGet("import-jobs/{jobId}/errors")]
    public virtual Task<PagedResultDto<ImportJobErrorDto>> GetImportJobErrorsAsync(Guid jobId, [FromQuery] PagedResultRequestDto input)
        => _importAppService.GetImportJobErrorsAsync(jobId, input);

    [HttpPost("import-google-drive")]
    public virtual async Task<ProductImportCsvResultDto> ImportFromGoogleDrive(
        [FromBody] ImportFromGoogleDriveInput input,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id?.ToString();
        return await _importAppService.ImportFromGoogleDriveAsync(input, userId, cancellationToken);
    }

    [HttpPost("import-csv")]
    [Consumes("multipart/form-data")]
    [IgnoreAntiforgeryToken]
    [DisableRequestSizeLimit]
    [RequestFormLimits(MultipartBodyLengthLimit = long.MaxValue)]
    public virtual async Task<ProductImportCsvResultDto> ImportCsv(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            throw new BusinessException(AppTechCommerceDomainErrorCodes.ProductImportEmptyFile);

        var maxSizeStr = await _settingProvider.GetOrNullAsync(AppTechCommerceSettings.ProductImport.MaxFileSizeBytes);
        var maxSize = long.TryParse(maxSizeStr, out var parsed) ? parsed : 1L * 1024 * 1024 * 1024;

        if (file.Length > maxSize)
            throw new BusinessException(AppTechCommerceDomainErrorCodes.ProductImportFileTooLarge)
                .WithData("FileSize", FormatBytes(file.Length))
                .WithData("MaxSize", FormatBytes(maxSize));

        var csvBytes = await file.GetAllBytesAsync();

        var userId = CurrentUser.Id?.ToString();
        return await _importAppService.ImportCsvAsync(csvBytes, file.FileName, userId, cancellationToken);
    }

    private static string FormatBytes(long bytes) => bytes switch
    {
        >= 1L * 1024 * 1024 * 1024 => $"{bytes / (1024.0 * 1024 * 1024):F1} GB",
        >= 1L * 1024 * 1024        => $"{bytes / (1024.0 * 1024):F1} MB",
        _                          => $"{bytes / 1024.0:F1} KB"
    };
}
