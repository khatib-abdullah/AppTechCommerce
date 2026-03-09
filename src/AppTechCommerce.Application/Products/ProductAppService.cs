using System;
using System.Linq;
using System.Threading.Tasks;
using AppTechCommerce.Permissions;
using AppTechCommerce.Products.Dtos;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace AppTechCommerce.Products;

[RemoteService(IsEnabled = false)]
[Authorize(AppTechCommercePermissions.Products.Default)]
public class ProductAppService : AppTechCommerceAppService, IProductAppService
{
    private readonly IProductRepository _productRepository;
    private readonly ProductManager _productManager;

    public ProductAppService(IProductRepository productRepository, ProductManager productManager)
    {
        _productRepository = productRepository;
        _productManager = productManager;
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
}
