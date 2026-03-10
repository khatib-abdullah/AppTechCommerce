using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AppTechCommerce.Orders.Dtos;
using AppTechCommerce.Products;
using AppTechCommerce.Products.Dtos;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Modularity;
using Xunit;

namespace AppTechCommerce.Orders;

public abstract class OrderAppService_Tests<TStartupModule> : AppTechCommerceApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly IOrderAppService   _orderAppService;
    private readonly IProductAppService _productAppService;

    protected OrderAppService_Tests()
    {
        _orderAppService   = GetRequiredService<IOrderAppService>();
        _productAppService = GetRequiredService<IProductAppService>();
    }

    // ── CreateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_Should_Create_Order_And_Decrement_Stock()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Widget", Price = 25m, StockQuantity = 10, Sku = "OS-CR-001"
        });

        var order = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 3 }]
        });

        order.Id.ShouldNotBe(Guid.Empty);
        order.Status.ShouldBe(OrderStatus.Pending);
        order.Items.Count.ShouldBe(1);
        order.Items[0].ProductId.ShouldBe(product.Id);
        order.Items[0].ProductName.ShouldBe("Widget");
        order.Items[0].Quantity.ShouldBe(3);
        order.Items[0].UnitPrice.ShouldBe(25m);
        order.TotalPrice.ShouldBe(75m);

        var updatedProduct = await _productAppService.GetAsync(product.Id);
        updatedProduct.StockQuantity.ShouldBe(7);
    }

    [Fact]
    public async Task CreateAsync_Should_Merge_Duplicate_Product_Lines()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Mergeable", Price = 10m, StockQuantity = 20, Sku = "OS-MERGE-001"
        });

        var order = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items =
            [
                new CreateOrderItemDto { ProductId = product.Id, Quantity = 3 },
                new CreateOrderItemDto { ProductId = product.Id, Quantity = 2 }
            ]
        });

        order.Items.Count.ShouldBe(1);
        order.Items[0].Quantity.ShouldBe(5);

        var updatedProduct = await _productAppService.GetAsync(product.Id);
        updatedProduct.StockQuantity.ShouldBe(15);
    }

    [Fact]
    public async Task CreateAsync_Should_Throw_When_Items_Is_Empty()
    {
        var ex = await Should.ThrowAsync<BusinessException>(
            () => _orderAppService.CreateAsync(new CreateOrderDto { Items = [] })
        );

        ex.Code.ShouldBe(AppTechCommerceDomainErrorCodes.OrderNoItems);
    }

    [Fact]
    public async Task CreateAsync_Should_Throw_When_Insufficient_Stock()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Scarce", Price = 100m, StockQuantity = 2, Sku = "OS-INSUF-001"
        });

        var ex = await Should.ThrowAsync<BusinessException>(
            () => _orderAppService.CreateAsync(new CreateOrderDto
            {
                Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 5 }]
            })
        );

        ex.Code.ShouldBe(AppTechCommerceDomainErrorCodes.OrderInsufficientStock);

        // Stock must not be decremented on failure
        var unchanged = await _productAppService.GetAsync(product.Id);
        unchanged.StockQuantity.ShouldBe(2);
    }

    [Fact]
    public async Task CreateAsync_Should_Report_All_Insufficient_Items_In_Error()
    {
        var p1 = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Low Stock A", Price = 10m, StockQuantity = 1, Sku = "OS-ALLIN-001"
        });
        var p2 = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Low Stock B", Price = 20m, StockQuantity = 2, Sku = "OS-ALLIN-002"
        });

        var ex = await Should.ThrowAsync<BusinessException>(
            () => _orderAppService.CreateAsync(new CreateOrderDto
            {
                Items =
                [
                    new CreateOrderItemDto { ProductId = p1.Id, Quantity = 5  }, // needs 5, has 1
                    new CreateOrderItemDto { ProductId = p2.Id, Quantity = 10 }, // needs 10, has 2
                ]
            })
        );

        ex.Code.ShouldBe(AppTechCommerceDomainErrorCodes.OrderInsufficientStock);

        ex.Data["Items"].ShouldNotBeNull();
        var items = (List<InsufficientStockItemDto>)ex.Data["Items"]!;
        items.Count.ShouldBe(2);
        items.ShouldContain(i => i.ProductId == p1.Id && i.Requested == 5  && i.Available == 1);
        items.ShouldContain(i => i.ProductId == p2.Id && i.Requested == 10 && i.Available == 2);
    }

    [Fact]
    public async Task CreateAsync_Should_Be_Atomic_No_Stock_Decremented_When_Any_Item_Is_Insufficient()
    {
        var sufficient = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "OK Stock", Price = 10m, StockQuantity = 10, Sku = "OS-ATOM-001"
        });
        var insufficient = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Bad Stock", Price = 20m, StockQuantity = 1, Sku = "OS-ATOM-002"
        });

        await Should.ThrowAsync<BusinessException>(
            () => _orderAppService.CreateAsync(new CreateOrderDto
            {
                Items =
                [
                    new CreateOrderItemDto { ProductId = sufficient.Id,   Quantity = 3 },
                    new CreateOrderItemDto { ProductId = insufficient.Id, Quantity = 5 }, // insufficient
                ]
            })
        );

        // Both stocks must be untouched — the decrement is all-or-nothing
        (await _productAppService.GetAsync(sufficient.Id)).StockQuantity.ShouldBe(10);
        (await _productAppService.GetAsync(insufficient.Id)).StockQuantity.ShouldBe(1);
    }

    [Fact]
    public async Task CreateAsync_Should_Throw_When_Product_Not_Found()
    {
        await Should.ThrowAsync<EntityNotFoundException>(
            () => _orderAppService.CreateAsync(new CreateOrderDto
            {
                Items = [new CreateOrderItemDto { ProductId = Guid.NewGuid(), Quantity = 1 }]
            })
        );
    }

    // ── GetAsync ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAsync_Should_Return_Order_With_Product_Name()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Keyboard", Price = 80m, StockQuantity = 5, Sku = "OS-GET-001"
        });

        var created = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        });

        var order = await _orderAppService.GetAsync(created.Id);

        order.Id.ShouldBe(created.Id);
        order.Status.ShouldBe(OrderStatus.Pending);
        order.Items.ShouldContain(i => i.ProductName == "Keyboard");
    }

    [Fact]
    public async Task GetAsync_Should_Throw_When_Not_Found()
    {
        await Should.ThrowAsync<EntityNotFoundException>(
            () => _orderAppService.GetAsync(Guid.NewGuid())
        );
    }

    // ── GetListAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetListAsync_Should_Return_Paged_Orders()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "List Item", Price = 10m, StockQuantity = 20, Sku = "OS-LIST-001"
        });

        await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        });
        await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 2 }]
        });

        var result = await _orderAppService.GetListAsync(new GetOrdersInput { MaxResultCount = 10 });

        result.TotalCount.ShouldBeGreaterThanOrEqualTo(2);
        result.Items.ShouldNotBeEmpty();
    }

    // ── GetMyOrdersAsync ──────────────────────────────────────────────────────

    [Fact]
    public async Task GetMyOrdersAsync_Should_Return_Orders_For_Current_User()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "My Item", Price = 15m, StockQuantity = 10, Sku = "OS-MY-001"
        });

        var order1 = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        });
        var order2 = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 2 }]
        });

        var result = await _orderAppService.GetMyOrdersAsync(new GetOrdersInput { MaxResultCount = 50 });

        result.TotalCount.ShouldBeGreaterThanOrEqualTo(2);
        result.Items.ShouldContain(o => o.Id == order1.Id);
        result.Items.ShouldContain(o => o.Id == order2.Id);
    }

    [Fact]
    public async Task GetMyOrdersAsync_Should_Include_StatusHistory()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "My History Item", Price = 20m, StockQuantity = 5, Sku = "OS-MYHI-001"
        });

        var created = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        });

        var result = await _orderAppService.GetMyOrdersAsync(new GetOrdersInput { MaxResultCount = 50 });

        result.Items.ShouldContain(o => o.Id == created.Id);
        var order = result.Items.First(o => o.Id == created.Id);
        order.StatusHistory.ShouldNotBeEmpty();
    }

    // ── CancelAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task CancelAsync_Should_Cancel_Order_And_Restore_Stock()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Cancellable", Price = 50m, StockQuantity = 8, Sku = "OS-CAN-001"
        });

        var order = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 5 }]
        });

        (await _productAppService.GetAsync(product.Id)).StockQuantity.ShouldBe(3);

        await _orderAppService.CancelAsync(order.Id);

        (await _productAppService.GetAsync(product.Id)).StockQuantity.ShouldBe(8);
        (await _orderAppService.GetAsync(order.Id)).Status.ShouldBe(OrderStatus.Cancelled);
    }

    [Fact]
    public async Task CancelAsync_Should_Throw_When_Already_Cancelled()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Double Cancel", Price = 10m, StockQuantity = 5, Sku = "OS-DC-001"
        });

        var order = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        });

        await _orderAppService.CancelAsync(order.Id);

        var ex = await Should.ThrowAsync<BusinessException>(
            () => _orderAppService.CancelAsync(order.Id)
        );

        ex.Code.ShouldBe(AppTechCommerceDomainErrorCodes.OrderAlreadyCancelled);
    }

    // ── StartProcessingAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task StartProcessingAsync_Should_Move_Order_To_Processing()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Process Me", Price = 20m, StockQuantity = 5, Sku = "OS-PROC-001"
        });

        var order = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        });

        await _orderAppService.StartProcessingAsync(order.Id);

        (await _orderAppService.GetAsync(order.Id)).Status.ShouldBe(OrderStatus.Processing);
    }

    [Fact]
    public async Task StartProcessingAsync_Should_Throw_When_Cancelled()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "No Process", Price = 10m, StockQuantity = 5, Sku = "OS-NP-001"
        });

        var order = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        });

        await _orderAppService.CancelAsync(order.Id);

        var ex = await Should.ThrowAsync<BusinessException>(
            () => _orderAppService.StartProcessingAsync(order.Id)
        );

        ex.Code.ShouldBe(AppTechCommerceDomainErrorCodes.OrderInvalidStatusTransition);
    }

    // ── CompleteAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task CompleteAsync_Should_Move_Order_To_Completed()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Complete Me", Price = 30m, StockQuantity = 5, Sku = "OS-COMP-001"
        });

        var order = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        });

        await _orderAppService.StartProcessingAsync(order.Id);
        await _orderAppService.CompleteAsync(order.Id);

        (await _orderAppService.GetAsync(order.Id)).Status.ShouldBe(OrderStatus.Completed);
    }

    [Fact]
    public async Task CompleteAsync_Should_Throw_When_Pending()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Skip Step", Price = 10m, StockQuantity = 5, Sku = "OS-SS-001"
        });

        var order = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        });

        var ex = await Should.ThrowAsync<BusinessException>(
            () => _orderAppService.CompleteAsync(order.Id)
        );

        ex.Code.ShouldBe(AppTechCommerceDomainErrorCodes.OrderInvalidStatusTransition);
    }

    // ── StatusHistory ─────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_Should_Return_Initial_Pending_Entry_In_StatusHistory()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "History Widget", Price = 10m, StockQuantity = 5, Sku = "OS-HIST-001"
        });

        var order = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        });

        order.StatusHistory.Count.ShouldBe(1);
        order.StatusHistory[0].FromStatus.ShouldBeNull();
        order.StatusHistory[0].ToStatus.ShouldBe(OrderStatus.Pending);
    }

    [Fact]
    public async Task GetAsync_Should_Include_StatusHistory_After_Transitions()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "History Full", Price = 10m, StockQuantity = 5, Sku = "OS-HISTF-001"
        });

        var created = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        });

        await _orderAppService.StartProcessingAsync(created.Id);
        await _orderAppService.CompleteAsync(created.Id);

        var order = await _orderAppService.GetAsync(created.Id);

        order.StatusHistory.Count.ShouldBe(3);
        order.StatusHistory.ShouldContain(h =>
            h.FromStatus == null && h.ToStatus == OrderStatus.Pending);
        order.StatusHistory.ShouldContain(h =>
            h.FromStatus == OrderStatus.Pending && h.ToStatus == OrderStatus.Processing);
        order.StatusHistory.ShouldContain(h =>
            h.FromStatus == OrderStatus.Processing && h.ToStatus == OrderStatus.Completed);
    }

    [Fact]
    public async Task CancelAsync_Should_Append_Cancellation_Entry_To_StatusHistory()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Cancel History", Price = 10m, StockQuantity = 5, Sku = "OS-HISTC-001"
        });

        var created = await _orderAppService.CreateAsync(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        });

        await _orderAppService.CancelAsync(created.Id);

        var order = await _orderAppService.GetAsync(created.Id);

        order.StatusHistory.Count.ShouldBe(2);
        order.StatusHistory.ShouldContain(h =>
            h.FromStatus == OrderStatus.Pending && h.ToStatus == OrderStatus.Cancelled);
    }
}
