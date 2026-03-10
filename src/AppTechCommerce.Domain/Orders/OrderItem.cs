using System;
using Volo.Abp.Domain.Entities;

namespace AppTechCommerce.Orders;

public class OrderItem : Entity<Guid>
{
    public virtual Guid OrderId { get; private set; }
    public virtual Guid ProductId { get; private set; }
    public virtual int Quantity { get; private set; }
    public virtual decimal UnitPrice { get; private set; }

    private OrderItem() { }

    internal OrderItem(Guid id, Guid orderId, Guid productId, int quantity, decimal unitPrice)
        : base(id)
    {
        OrderId   = orderId;
        ProductId = productId;
        Quantity  = quantity;
        UnitPrice = unitPrice;
    }
}
