using System;

namespace AppTechCommerce.Orders.Dtos;

public class InsufficientStockItemDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public int Requested { get; set; }
    public int Available { get; set; }
}
