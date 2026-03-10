using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.ProductImports;
using AppTechCommerce.Products;
using AppTechCommerce.Products.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace AppTechCommerce.Controllers.Products;

[Area("app")]
[Route("api/app/products")]
public class ProductsController : AppTechCommerceController, IProductAppService
{
    private readonly IProductAppService _productAppService;
    private readonly IProductImportAppService _importAppService;

    public ProductsController(IProductAppService productAppService, IProductImportAppService importAppService)
    {
        _productAppService = productAppService;
        _importAppService = importAppService;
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

    [HttpGet("import-jobs/{jobId}")]
    public virtual Task<ProductImportJobStatusDto> GetImportJobAsync(Guid jobId)
        => _importAppService.GetImportJobAsync(jobId);

    [HttpPost("import-csv")]
    [Consumes("multipart/form-data")]
    [IgnoreAntiforgeryToken]
    public virtual async Task<ProductImportCsvResultDto> ImportCsv(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            throw new UserFriendlyException("Please upload a non-empty CSV file.");

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken);

        var userId = CurrentUser.Id?.ToString();
        return await _importAppService.ImportCsvAsync(stream.ToArray(), file.FileName, userId, cancellationToken);
    }
}
