using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.Orders;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace AppTechCommerce.EntityFrameworkCore;

public class OrderRepository
    : EfCoreRepository<AppTechCommerceDbContext, Order, Guid>, IOrderRepository
{
    public OrderRepository(IDbContextProvider<AppTechCommerceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<Order?> GetWithItemsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        return await dbSet
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public async Task<(long TotalCount, List<Order> Items)> GetPagedWithItemsAsync(
        int skipCount,
        int maxResultCount,
        string? sorting,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        var query = dbSet.Include(o => o.Items).Include(o => o.StatusHistory);

        var totalCount = await query.LongCountAsync(cancellationToken);

        var sortExpression = string.IsNullOrWhiteSpace(sorting)
            ? nameof(Order.CreationTime) + " DESC"
            : sorting;

        var items = await query
            .OrderBy(sortExpression)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(cancellationToken);

        return (totalCount, items);
    }

    public async Task<(long TotalCount, List<Order> Items)> GetPagedByCreatorAsync(
        Guid creatorId,
        int skipCount,
        int maxResultCount,
        string? sorting,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        var query = dbSet
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .Where(o => o.CreatorId == creatorId);

        var totalCount = await query.LongCountAsync(cancellationToken);

        var sortExpression = string.IsNullOrWhiteSpace(sorting)
            ? nameof(Order.CreationTime) + " DESC"
            : sorting;

        var items = await query
            .OrderBy(sortExpression)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(cancellationToken);

        return (totalCount, items);
    }

    public async Task<List<Order>> GetExpiredPendingOrdersAsync(
        DateTime cutoffTime,
        int maxBatchSize = 500,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        return await dbSet
            .Include(o => o.Items)
            .Where(o => o.Status == OrderStatus.Pending && o.CreationTime < cutoffTime)
            .OrderBy(o => o.CreationTime)   // oldest first; deterministic across batches
            .Take(maxBatchSize)
            .ToListAsync(cancellationToken);
    }
}
