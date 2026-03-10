using System.ComponentModel.DataAnnotations;

namespace AppTechCommerce.Products.Dtos;

public class UpdateProductDto
{
    [Required]
    [MaxLength(ProductConsts.MaxNameLength)]
    public string Name { get; set; } = null!;

    [MaxLength(ProductConsts.MaxDescriptionLength)]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999.99")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    [Required]
    [MaxLength(ProductConsts.MaxSkuLength)]
    public string Sku { get; set; } = null!;
}
