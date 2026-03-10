using System;
using System.Collections.Generic;

namespace AppTechCommerce.Orders;

public class OrderManager : AppTechCommerceDomainService
{
    public Order Create(Guid orderId, IEnumerable<(Guid ProductId, int Quantity, decimal UnitPrice)> items)
    {
        var order = new Order(orderId, Clock.Now);

        foreach (var (productId, quantity, unitPrice) in items)
            order.AddItem(GuidGenerator.Create(), productId, quantity, unitPrice);

        return order;
    }

    public void StartProcessing(Order order) => order.StartProcessing(Clock.Now);

    public void Complete(Order order) => order.Complete(Clock.Now);

    public void Cancel(Order order) => order.Cancel(Clock.Now);
}
