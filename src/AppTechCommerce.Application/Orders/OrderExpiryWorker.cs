using System;
using System.Threading.Tasks;
using AppTechCommerce.Products;
using AppTechCommerce.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace AppTechCommerce.Orders;

public class OrderExpiryWorker : AsyncPeriodicBackgroundWorkerBase
{
    private readonly IClock _clock;

    public OrderExpiryWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory, IClock clock)
        : base(timer, serviceScopeFactory)
    {
        _clock = clock;
        // Default period; updated each tick from settings so changes take effect without restart.
        Timer.Period = 5 * 60 * 1000;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var settingProvider   = workerContext.ServiceProvider.GetRequiredService<ISettingProvider>();
        var intervalMinutes   = await settingProvider.GetAsync<int>(AppTechCommerceSettings.OrderExpiry.CheckIntervalMinutes);
        var timeoutMinutes    = await settingProvider.GetAsync<int>(AppTechCommerceSettings.OrderExpiry.PendingTimeoutMinutes);

        // Sync timer period so runtime setting changes take effect on the next tick
        Timer.Period = intervalMinutes * 60 * 1000;

        var cutoff            = _clock.Now.AddMinutes(-timeoutMinutes);
        var orderRepository   = workerContext.ServiceProvider.GetRequiredService<IOrderRepository>();
        var productRepository = workerContext.ServiceProvider.GetRequiredService<IProductRepository>();
        var orderManager      = workerContext.ServiceProvider.GetRequiredService<OrderManager>();
        var unitOfWorkManager = workerContext.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();

        const int batchSize   = 500;
        var expiredOrders     = await orderRepository.GetExpiredPendingOrdersAsync(cutoff, batchSize);
        if (expiredOrders.Count == 0)
            return;

        Logger.LogInformation("Expiring {Count} pending order(s) older than {Cutoff:u}.", expiredOrders.Count, cutoff);

        if (expiredOrders.Count == batchSize)
            Logger.LogWarning("Expiry batch reached limit of {BatchSize}; additional expired orders will be processed next interval.", batchSize);

        foreach (var order in expiredOrders)
        {
            using var uow = unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            try
            {
                orderManager.Cancel(order);

                foreach (var item in order.Items)
                    await productRepository.RestoreStockAsync(item.ProductId, item.Quantity);

                await orderRepository.UpdateAsync(order);
                await uow.CompleteAsync();

                Logger.LogInformation("Order {OrderId} expired and cancelled.", order.Id);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to expire order {OrderId}.", order.Id);
                await uow.RollbackAsync();
            }
        }
    }
}
