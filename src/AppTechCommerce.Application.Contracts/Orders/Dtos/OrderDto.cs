using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp.Application.Dtos;

namespace AppTechCommerce.Orders.Dtos;

public class OrderDto : AuditedEntityDto<Guid>
{
    public OrderStatus Status { get; set; }
    public List<OrderItemDto> Items { get; set; } = [];
    public decimal TotalPrice => Items.Sum(i => i.SubTotal);
    public List<OrderStatusHistoryDto> StatusHistory { get; set; } = [];
}
