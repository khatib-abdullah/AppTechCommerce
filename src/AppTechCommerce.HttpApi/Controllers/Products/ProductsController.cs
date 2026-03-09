using System;
using System.Threading.Tasks;
using AppTechCommerce.Products;
using AppTechCommerce.Products.Dtos;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;

namespace AppTechCommerce.Controllers.Products;

[Area("app")]
[Route("api/app/products")]
public class ProductsController : AppTechCommerceController, IProductAppService
{
    private readonly IProductAppService _productAppService;

    public ProductsController(IProductAppService productAppService)
    {
        _productAppService = productAppService;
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
}
