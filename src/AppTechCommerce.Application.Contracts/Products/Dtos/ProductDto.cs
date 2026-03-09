using System;
using Volo.Abp.Application.Dtos;

namespace AppTechCommerce.Products.Dtos;

public class ProductDto : AuditedEntityDto<Guid>
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public string Sku { get; set; } = null!;
}
