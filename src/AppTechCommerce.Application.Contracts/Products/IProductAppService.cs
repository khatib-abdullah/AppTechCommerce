using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AppTechCommerce.Products.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace AppTechCommerce.Products;

public interface IProductAppService : IApplicationService
{
    Task<ProductDto> GetAsync(Guid id);
    Task<PagedResultDto<ProductDto>> GetListAsync(GetProductsInput input);
    Task<ProductDto> CreateAsync(CreateProductDto input);
    Task<ProductDto> UpdateAsync(Guid id, UpdateProductDto input);
    Task DeleteAsync(Guid id);

    /// <summary>
    /// Search-as-you-type: returns up to 10 matching products.
    /// Term must be at least 3 characters.
    /// </summary>
    Task<List<ProductAutocompleteItemDto>> AutocompleteAsync(string term);
}
