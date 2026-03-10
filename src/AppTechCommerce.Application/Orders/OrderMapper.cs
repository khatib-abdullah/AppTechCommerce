using AppTechCommerce.Orders.Dtos;
using Riok.Mapperly.Abstractions;
using Volo.Abp.Mapperly;

namespace AppTechCommerce.Orders;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class OrderMapper : MapperBase<Order, OrderDto>
{
    public override partial OrderDto Map(Order source);

    public override partial void Map(Order source, OrderDto destination);

    /// <summary>
    /// Maps an order item. ProductName has no source on OrderItem and must be set by the caller.
    /// </summary>
    [MapperIgnoreTarget(nameof(OrderItemDto.ProductName))]
    private partial OrderItemDto MapOrderItem(OrderItem source);

    private partial OrderStatusHistoryDto MapHistory(OrderStatusHistory source);
}
