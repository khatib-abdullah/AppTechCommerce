using System;
using System.Linq;
using System.Threading.Tasks;
using AppTechCommerce.Products;
using Shouldly;
using Volo.Abp.Modularity;
using Volo.Abp.Timing;
using Xunit;

namespace AppTechCommerce.Orders;

public abstract class OrderRepository_Tests<TStartupModule> : AppTechCommerceDomainTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly IOrderRepository   _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly OrderManager       _orderManager;
    private readonly ProductManager     _productManager;
    private readonly IClock             _clock;

    protected OrderRepository_Tests()
    {
        _orderRepository   = GetRequiredService<IOrderRepository>();
        _productRepository = GetRequiredService<IProductRepository>();
        _orderManager      = GetRequiredService<OrderManager>();
        _productManager    = GetRequiredService<ProductManager>();
        _clock             = GetRequiredService<IClock>();
    }

    /// <summary>Creates a Pending order with one item and persists both product and order.</summary>
    private async Task<Guid> CreateAndSavePendingOrderAsync(string productSku)
    {
        Guid orderId = Guid.Empty;
        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productManager.CreateAsync("Expiry Test Product", 10m, 5, productSku);
            await _productRepository.InsertAsync(product);

            var order = _orderManager.Create(Guid.NewGuid(), [(product.Id, 1, product.Price)]);
            await _orderRepository.InsertAsync(order);
            orderId = order.Id;
        });
        return orderId;
    }

    // ── Basic filter ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetExpiredPendingOrdersAsync_Should_Return_Pending_Orders_Before_Cutoff()
    {
        var orderId = await CreateAndSavePendingOrderAsync("ORP-001");
        var cutoff  = _clock.Now.AddHours(1); // future — all recently-created orders are before it

        var result = await _orderRepository.GetExpiredPendingOrdersAsync(cutoff);

        result.ShouldContain(o => o.Id == orderId);
    }

    [Fact]
    public async Task GetExpiredPendingOrdersAsync_Should_Not_Return_Recent_Orders_When_Cutoff_Is_In_The_Past()
    {
        var orderId = await CreateAndSavePendingOrderAsync("ORP-002");
        var cutoff  = _clock.Now.AddHours(-1); // past — excludes orders created moments ago

        var result = await _orderRepository.GetExpiredPendingOrdersAsync(cutoff);

        result.ShouldNotContain(o => o.Id == orderId);
    }

    // ── Status filter ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetExpiredPendingOrdersAsync_Should_Not_Return_Processing_Orders()
    {
        var orderId = await CreateAndSavePendingOrderAsync("ORP-003");

        await WithUnitOfWorkAsync(async () =>
        {
            var order = await _orderRepository.GetAsync(orderId);
            _orderManager.StartProcessing(order);
            await _orderRepository.UpdateAsync(order);
        });

        var cutoff = _clock.Now.AddHours(1);
        var result = await _orderRepository.GetExpiredPendingOrdersAsync(cutoff);

        result.ShouldNotContain(o => o.Id == orderId);
    }

    [Fact]
    public async Task GetExpiredPendingOrdersAsync_Should_Not_Return_Cancelled_Orders()
    {
        var orderId = await CreateAndSavePendingOrderAsync("ORP-004");

        await WithUnitOfWorkAsync(async () =>
        {
            var order = await _orderRepository.GetWithItemsAsync(orderId);
            _orderManager.Cancel(order!);
            await _orderRepository.UpdateAsync(order!);
        });

        var cutoff = _clock.Now.AddHours(1);
        var result = await _orderRepository.GetExpiredPendingOrdersAsync(cutoff);

        result.ShouldNotContain(o => o.Id == orderId);
    }

    // ── Batch size ────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetExpiredPendingOrdersAsync_Should_Respect_MaxBatchSize()
    {
        for (var i = 1; i <= 5; i++)
            await CreateAndSavePendingOrderAsync($"ORP-BATCH-{i:D3}");

        var cutoff = _clock.Now.AddHours(1);

        // Verify there are at least 5 matching orders so the limit will be exercised
        var all     = await _orderRepository.GetExpiredPendingOrdersAsync(cutoff, maxBatchSize: 1000);
        all.Count.ShouldBeGreaterThanOrEqualTo(5);

        var limited = await _orderRepository.GetExpiredPendingOrdersAsync(cutoff, maxBatchSize: 3);
        limited.Count.ShouldBe(3);
    }

    // ── Navigation properties ─────────────────────────────────────────────────

    [Fact]
    public async Task GetExpiredPendingOrdersAsync_Should_Include_Order_Items()
    {
        var orderId = await CreateAndSavePendingOrderAsync("ORP-ITEMS-001");
        var cutoff  = _clock.Now.AddHours(1);

        var result = await _orderRepository.GetExpiredPendingOrdersAsync(cutoff);

        var found = result.FirstOrDefault(o => o.Id == orderId);
        found.ShouldNotBeNull();
        found!.Items.Count.ShouldBe(1);
    }
}
