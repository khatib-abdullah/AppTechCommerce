using System.Collections.Generic;
using AppTechCommerce.Products.Dtos;

namespace AppTechCommerce.Products;

public class ProductAutocompleteCacheItem
{
    public List<ProductAutocompleteItemDto> Items { get; set; } = new();
}
