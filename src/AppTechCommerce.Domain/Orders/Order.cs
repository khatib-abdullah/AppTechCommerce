using System;
using System.Collections.Generic;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace AppTechCommerce.Orders;

public class Order : AuditedAggregateRoot<Guid>
{
    public virtual OrderStatus Status { get; private set; }

    private readonly List<OrderItem> _items = [];
    public virtual IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    private readonly List<OrderStatusHistory> _statusHistory = [];
    public virtual IReadOnlyCollection<OrderStatusHistory> StatusHistory => _statusHistory.AsReadOnly();

    private Order() { }

    internal Order(Guid id, DateTime occurredAt) : base(id)
    {
        Status = OrderStatus.Pending;
        RecordTransition(null, OrderStatus.Pending, occurredAt);
    }

    internal void AddItem(Guid itemId, Guid productId, int quantity, decimal unitPrice)
    {
        _items.Add(new OrderItem(itemId, Id, productId, quantity, unitPrice));
    }

    public void Cancel(DateTime occurredAt)
    {
        if (Status == OrderStatus.Completed)
            throw new BusinessException(AppTechCommerceDomainErrorCodes.OrderCannotBeCancelled);

        if (Status == OrderStatus.Cancelled)
            throw new BusinessException(AppTechCommerceDomainErrorCodes.OrderAlreadyCancelled);

        var previous = Status;
        Status = OrderStatus.Cancelled;
        RecordTransition(previous, OrderStatus.Cancelled, occurredAt);
    }

    public void StartProcessing(DateTime occurredAt)
    {
        if (Status != OrderStatus.Pending)
            throw new BusinessException(AppTechCommerceDomainErrorCodes.OrderInvalidStatusTransition);

        Status = OrderStatus.Processing;
        RecordTransition(OrderStatus.Pending, OrderStatus.Processing, occurredAt);
    }

    public void Complete(DateTime occurredAt)
    {
        if (Status != OrderStatus.Processing)
            throw new BusinessException(AppTechCommerceDomainErrorCodes.OrderInvalidStatusTransition);

        Status = OrderStatus.Completed;
        RecordTransition(OrderStatus.Processing, OrderStatus.Completed, occurredAt);
    }

    private void RecordTransition(OrderStatus? from, OrderStatus to, DateTime occurredAt)
    {
        _statusHistory.Add(new OrderStatusHistory(Guid.NewGuid(), Id, from, to, occurredAt));
    }
}
