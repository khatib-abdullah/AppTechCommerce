using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AppTechCommerce.Orders.Dtos;
using AppTechCommerce.Permissions;
using AppTechCommerce.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace AppTechCommerce.Orders;

[RemoteService(IsEnabled = false)]
[ExposeServices(typeof(IOrderAppService))]
[Authorize(AppTechCommercePermissions.Orders.Default)]
public class OrderAppService : AppTechCommerceAppService, IOrderAppService
{
    private IOrderRepository OrderRepository => LazyServiceProvider.LazyGetRequiredService<IOrderRepository>();
    private IProductRepository ProductRepository => LazyServiceProvider.LazyGetRequiredService<IProductRepository>();
    private OrderManager OrderManager => LazyServiceProvider.LazyGetRequiredService<OrderManager>();

    public virtual async Task<OrderDto> GetAsync(Guid id)
    {
        var order = await OrderRepository.GetWithItemsAsync(id)
            ?? throw new EntityNotFoundException(typeof(Order), id);

        var productMap = await LoadProductMapAsync(order.Items.Select(i => i.ProductId));
        return MapWithProductNames(order, productMap);
    }

    public virtual async Task<PagedResultDto<OrderDto>> GetListAsync(GetOrdersInput input)
    {
        var (totalCount, orders) = await OrderRepository.GetPagedWithItemsAsync(
            input.SkipCount,
            input.MaxResultCount,
            input.Sorting);

        return await ToPagedResultAsync(totalCount, orders);
    }

    public virtual async Task<PagedResultDto<OrderDto>> GetMyOrdersAsync(GetOrdersInput input)
    {
        var currentUserId = CurrentUser.GetId();

        var (totalCount, orders) = await OrderRepository.GetPagedByCreatorAsync(
            currentUserId,
            input.SkipCount,
            input.MaxResultCount,
            input.Sorting);

        return await ToPagedResultAsync(totalCount, orders);
    }

    [Authorize(AppTechCommercePermissions.Orders.Create)]
    public virtual async Task<OrderDto> CreateAsync(CreateOrderDto input)
    {
        if (input.Items.Count == 0)
            throw new BusinessException(AppTechCommerceDomainErrorCodes.OrderNoItems);

        var productIds = input.Items.Select(i => i.ProductId).Distinct().ToList();

        // Merge duplicate product lines and sort by ascending ID — deadlock prevention
        var mergedItems = input.Items
            .GroupBy(i => i.ProductId)
            .Select(g => new CreateOrderItemDto { ProductId = g.Key, Quantity = g.Sum(i => i.Quantity) })
            .OrderBy(i => i.ProductId)
            .ToList();

        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

        // Load inside the UoW so the price snapshot is consistent with the stock decrement
        var products = await ProductRepository.GetListAsync(p => productIds.Contains(p.Id));

        if (products.Count != productIds.Count)
        {
            var foundIds  = products.Select(p => p.Id).ToHashSet();
            var missingId = productIds.First(id => !foundIds.Contains(id));
            throw new EntityNotFoundException(typeof(Product), missingId);
        }

        var productMap = products.ToDictionary(p => p.Id);

        // Pre-check: collect all stock failures for a comprehensive error response
        var insufficientItems = mergedItems
            .Where(item => productMap[item.ProductId].StockQuantity < item.Quantity)
            .Select(item =>
            {
                var p = productMap[item.ProductId];
                return new InsufficientStockItemDto
                {
                    ProductId   = item.ProductId,
                    ProductName = p.Name,
                    Requested   = item.Quantity,
                    Available   = p.StockQuantity
                };
            })
            .ToList();

        if (insufficientItems.Count > 0)
            throw new BusinessException(AppTechCommerceDomainErrorCodes.OrderInsufficientStock)
                .WithData("Items", insufficientItems);

        // Atomic conditional UPDATE per product — lock-free, no retry needed
        foreach (var item in mergedItems)
        {
            if (!await ProductRepository.TryDecrementStockAsync(item.ProductId, item.Quantity))
            {
                await uow.RollbackAsync();
                throw new BusinessException(AppTechCommerceDomainErrorCodes.OrderInsufficientStock);
            }
        }

        var order = OrderManager.Create(
            GuidGenerator.Create(),
            mergedItems.Select(item => (item.ProductId, item.Quantity, productMap[item.ProductId].Price)));

        await OrderRepository.InsertAsync(order);
        await uow.CompleteAsync();

        Logger.LogInformation("Order {OrderId} created with {ItemCount} item(s).", order.Id, order.Items.Count);
        return MapWithProductNames(order, productMap);
    }

    [Authorize(AppTechCommercePermissions.Orders.Cancel)]
    public virtual async Task CancelAsync(Guid id)
    {
        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

        var order = await OrderRepository.GetWithItemsAsync(id)
            ?? throw new EntityNotFoundException(typeof(Order), id);

        OrderManager.Cancel(order);

        foreach (var item in order.Items)
            await ProductRepository.RestoreStockAsync(item.ProductId, item.Quantity);

        await OrderRepository.UpdateAsync(order);
        await uow.CompleteAsync();

        Logger.LogInformation("Order {OrderId} cancelled.", id);
    }

    [Authorize(AppTechCommercePermissions.Orders.Manage)]
    public virtual async Task StartProcessingAsync(Guid id)
    {
        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

        var order = await OrderRepository.GetAsync(id);
        OrderManager.StartProcessing(order);

        await OrderRepository.UpdateAsync(order);
        await uow.CompleteAsync();

        Logger.LogInformation("Order {OrderId} moved to Processing.", id);
    }

    [Authorize(AppTechCommercePermissions.Orders.Manage)]
    public virtual async Task CompleteAsync(Guid id)
    {
        using var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

        var order = await OrderRepository.GetAsync(id);
        OrderManager.Complete(order);

        await OrderRepository.UpdateAsync(order);
        await uow.CompleteAsync();

        Logger.LogInformation("Order {OrderId} completed.", id);
    }

    private async Task<Dictionary<Guid, Product>> LoadProductMapAsync(IEnumerable<Guid> productIds)
    {
        var ids = productIds.Distinct().ToList();
        if (ids.Count == 0) return [];
        var products = await ProductRepository.GetListAsync(p => ids.Contains(p.Id));
        return products.ToDictionary(p => p.Id);
    }

    private OrderDto MapWithProductNames(Order order, Dictionary<Guid, Product> productMap)
    {
        var dto = ObjectMapper.Map<Order, OrderDto>(order);
        foreach (var item in dto.Items)
            item.ProductName = productMap.TryGetValue(item.ProductId, out var p) ? p.Name : string.Empty;
        return dto;
    }

    private async Task<PagedResultDto<OrderDto>> ToPagedResultAsync(long totalCount, List<Order> orders)
    {
        var productMap = await LoadProductMapAsync(
            orders.SelectMany(o => o.Items.Select(i => i.ProductId)));

        var dtos = orders.Select(o => MapWithProductNames(o, productMap)).ToList();
        return new PagedResultDto<OrderDto>(totalCount, dtos);
    }
}
