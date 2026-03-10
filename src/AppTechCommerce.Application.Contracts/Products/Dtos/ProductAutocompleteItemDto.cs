using System;

namespace AppTechCommerce.Products.Dtos;

public class ProductAutocompleteItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string Sku { get; set; } = null!;
    public decimal Price { get; set; }
}
