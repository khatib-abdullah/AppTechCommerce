using System;

namespace AppTechCommerce.Orders.Dtos;

public class OrderStatusHistoryDto
{
    public OrderStatus? FromStatus { get; set; }
    public OrderStatus ToStatus { get; set; }
    public DateTime OccurredAt { get; set; }
}
