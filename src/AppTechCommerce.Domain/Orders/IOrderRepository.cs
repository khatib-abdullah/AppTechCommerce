using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace AppTechCommerce.Orders;

public interface IOrderRepository : IRepository<Order, Guid>
{
    Task<Order?> GetWithItemsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(long TotalCount, List<Order> Items)> GetPagedWithItemsAsync(
        int skipCount,
        int maxResultCount,
        string? sorting,
        CancellationToken cancellationToken = default);

    Task<(long TotalCount, List<Order> Items)> GetPagedByCreatorAsync(
        Guid creatorId,
        int skipCount,
        int maxResultCount,
        string? sorting,
        CancellationToken cancellationToken = default);

    Task<List<Order>> GetExpiredPendingOrdersAsync(
        DateTime cutoffTime,
        int maxBatchSize = 500,
        CancellationToken cancellationToken = default);
}
