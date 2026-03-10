using System;
using System.Threading.Tasks;
using AppTechCommerce.Orders;
using AppTechCommerce.Orders.Dtos;
using AppTechCommerce.Products;
using AppTechCommerce.Products.Dtos;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace AppTechCommerce.EntityFrameworkCore.Applications;

[Collection(AppTechCommerceTestConsts.CollectionDefinitionName)]
public class EfCoreOrderConcurrency_Tests : AppTechCommerceEntityFrameworkCoreTestBase
{
    private readonly IOrderAppService   _orderAppService;
    private readonly IProductAppService _productAppService;
    private readonly IProductRepository _productRepository;
    private readonly ProductManager     _productManager;

    public EfCoreOrderConcurrency_Tests()
    {
        _orderAppService   = GetRequiredService<IOrderAppService>();
        _productAppService = GetRequiredService<IProductAppService>();
        _productRepository = GetRequiredService<IProductRepository>();
        _productManager    = GetRequiredService<ProductManager>();
    }

    // ── TryDecrementStockAsync ────────────────────────────────────────────────

    /// <summary>
    /// The SQL conditional UPDATE returns true and commits when stock is sufficient.
    /// </summary>
    [Fact]
    public async Task TryDecrementStockAsync_Returns_True_And_Decrements_When_Stock_Is_Sufficient()
    {
        Guid productId = Guid.Empty;
        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productManager.CreateAsync("Stock Decrement", 10m, 5, "OC-DEC-001");
            await _productRepository.InsertAsync(product);
            productId = product.Id;
        });

        var result = await _productRepository.TryDecrementStockAsync(productId, 3);

        result.ShouldBeTrue();
        (await _productRepository.GetAsync(productId)).StockQuantity.ShouldBe(2);
    }

    /// <summary>
    /// The SQL conditional UPDATE returns false without modifying the row when stock is insufficient.
    /// This is the core over-sell guard: UPDATE WHERE StockQuantity >= qty matches 0 rows.
    /// </summary>
    [Fact]
    public async Task TryDecrementStockAsync_Returns_False_And_Does_Not_Modify_When_Insufficient()
    {
        Guid productId = Guid.Empty;
        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productManager.CreateAsync("Scarce Stock", 10m, 2, "OC-SCAR-001");
            await _productRepository.InsertAsync(product);
            productId = product.Id;
        });

        var result = await _productRepository.TryDecrementStockAsync(productId, 5);

        result.ShouldBeFalse();
        (await _productRepository.GetAsync(productId)).StockQuantity.ShouldBe(2); // unchanged
    }

    /// <summary>
    /// Two concurrent decrements for the last unit — exactly one must succeed at the SQL level.
    /// Stock must end at 0, never -1.
    /// </summary>
    [Fact]
    public async Task TryDecrementStockAsync_Only_One_Succeeds_When_Two_Race_For_Last_Unit()
    {
        Guid productId = Guid.Empty;
        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productManager.CreateAsync("Race Target", 10m, 1, "OC-RACE-001");
            await _productRepository.InsertAsync(product);
            productId = product.Id;
        });

        // Start both tasks before awaiting so they can interleave on async boundaries
        var task1 = _productRepository.TryDecrementStockAsync(productId, 1);
        var task2 = _productRepository.TryDecrementStockAsync(productId, 1);

        var result1 = await task1;
        var result2 = await task2;

        // Exactly one SQL update wins — the other sees stock=0 and matches 0 rows
        (result1 ^ result2).ShouldBeTrue("exactly one decrement should succeed");
        (await _productRepository.GetAsync(productId)).StockQuantity.ShouldBe(0);
    }

    // ── End-to-end concurrent orders ─────────────────────────────────────────

    /// <summary>
    /// Two orders are placed concurrently for the last available unit.
    /// Exactly one must succeed and the other must receive InsufficientStock.
    /// Stock must end at 0 — never negative (no over-sell).
    /// </summary>
    [Fact]
    public async Task CreateAsync_Prevents_Oversell_When_Two_Orders_Race_For_Last_Unit()
    {
        var product = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Last Unit", Price = 99m, StockQuantity = 1, Sku = "OC-LAST-001"
        });

        var input = new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 1 }]
        };

        // Start both tasks before awaiting either so they can interleave
        var task1 = _orderAppService.CreateAsync(input);
        var task2 = _orderAppService.CreateAsync(input);

        int successCount = 0, insufficientCount = 0;

        foreach (var task in new[] { task1, task2 })
        {
            try
            {
                await task;
                successCount++;
            }
            catch (BusinessException ex) when (ex.Code == AppTechCommerceDomainErrorCodes.OrderInsufficientStock)
            {
                insufficientCount++;
            }
        }

        successCount.ShouldBe(1);
        insufficientCount.ShouldBe(1);

        // Stock must be 0 — never negative (no over-sell)
        (await _productAppService.GetAsync(product.Id)).StockQuantity.ShouldBe(0);
    }
}
