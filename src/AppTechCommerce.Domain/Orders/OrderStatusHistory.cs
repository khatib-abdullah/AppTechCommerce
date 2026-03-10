using System;
using Volo.Abp.Domain.Entities;

namespace AppTechCommerce.Orders;

public class OrderStatusHistory : Entity<Guid>
{
    public virtual Guid OrderId { get; private set; }
    public virtual OrderStatus? FromStatus { get; private set; }
    public virtual OrderStatus ToStatus { get; private set; }
    public virtual DateTime OccurredAt { get; private set; }

    private OrderStatusHistory() { }

    internal OrderStatusHistory(Guid id, Guid orderId, OrderStatus? fromStatus, OrderStatus toStatus, DateTime occurredAt)
        : base(id)
    {
        OrderId    = orderId;
        FromStatus = fromStatus;
        ToStatus   = toStatus;
        OccurredAt = occurredAt;
    }
}
