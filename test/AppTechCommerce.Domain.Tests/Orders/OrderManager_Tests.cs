using System;
using System.Threading.Tasks;
using AppTechCommerce.Orders;
using AppTechCommerce.Products;
using Shouldly;
using Volo.Abp.Modularity;
using Xunit;

namespace AppTechCommerce.Orders;

public abstract class OrderManager_Tests<TStartupModule> : AppTechCommerceDomainTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly OrderManager       _orderManager;
    private readonly ProductManager     _productManager;
    private readonly IOrderRepository   _orderRepository;
    private readonly IProductRepository _productRepository;

    protected OrderManager_Tests()
    {
        _orderManager      = GetRequiredService<OrderManager>();
        _productManager    = GetRequiredService<ProductManager>();
        _orderRepository   = GetRequiredService<IOrderRepository>();
        _productRepository = GetRequiredService<IProductRepository>();
    }

    [Fact]
    public void Create_Should_Return_Pending_Order_With_Correct_Items()
    {
        var productId1 = Guid.NewGuid();
        var productId2 = Guid.NewGuid();

        var order = _orderManager.Create(Guid.NewGuid(),
        [
            (productId1, 2, 15m),
            (productId2, 5, 30m)
        ]);

        order.Status.ShouldBe(OrderStatus.Pending);
        order.Items.Count.ShouldBe(2);
        order.Items.ShouldContain(i => i.ProductId == productId1 && i.Quantity == 2 && i.UnitPrice == 15m);
        order.Items.ShouldContain(i => i.ProductId == productId2 && i.Quantity == 5 && i.UnitPrice == 30m);
    }

    [Fact]
    public async Task Cancel_Should_Cancel_Order_And_Restore_Stock()
    {
        var productId = Guid.Empty;

        // Arrange: insert product first so TryDecrementStockAsync can find it in DB
        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productManager.CreateAsync("Restore Test", 20m, 10, "OM-CANCEL-001");
            await _productRepository.InsertAsync(product);
            productId = product.Id;
        });

        // Decrement stock to simulate a prior reservation
        await WithUnitOfWorkAsync(async () =>
        {
            await _productRepository.TryDecrementStockAsync(productId, 4); // stock → 6
        });

        var orderId = Guid.Empty;

        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productRepository.GetAsync(productId);
            var order   = _orderManager.Create(Guid.NewGuid(), [(product.Id, 4, product.Price)]);
            await _orderRepository.InsertAsync(order);
            orderId = order.Id;
        });

        // Act: cancel the order and restore stock
        await WithUnitOfWorkAsync(async () =>
        {
            var order = await _orderRepository.GetWithItemsAsync(orderId);
            _orderManager.Cancel(order!);

            foreach (var item in order!.Items)
                await _productRepository.RestoreStockAsync(item.ProductId, item.Quantity);

            await _orderRepository.UpdateAsync(order);
        });

        // Assert
        var finalProduct = await _productRepository.GetAsync(productId);
        finalProduct.StockQuantity.ShouldBe(10); // 6 + 4 = 10

        var finalOrder = await _orderRepository.GetWithItemsAsync(orderId);
        finalOrder!.Status.ShouldBe(OrderStatus.Cancelled);
    }
}
