using System;
using System.Threading.Tasks;
using AppTechCommerce.Products;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Modularity;
using Xunit;

namespace AppTechCommerce.Products;

public abstract class ProductManager_Tests<TStartupModule> : AppTechCommerceDomainTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly ProductManager _productManager;
    private readonly IProductRepository _productRepository;

    protected ProductManager_Tests()
    {
        _productManager = GetRequiredService<ProductManager>();
        _productRepository = GetRequiredService<IProductRepository>();
    }

    [Fact]
    public async Task CreateAsync_Should_Create_Product_With_Valid_Data()
    {
        var productId = Guid.Empty;

        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productManager.CreateAsync(
                name: "Ergonomic Chair",
                price: 299.99m,
                stockQuantity: 50,
                sku: "CHAIR-ERG-001"
            );
            await _productRepository.InsertAsync(product);
            productId = product.Id;
        });

        var result = await _productRepository.GetAsync(productId);
        result.Name.ShouldBe("Ergonomic Chair");
        result.Price.ShouldBe(299.99m);
        result.StockQuantity.ShouldBe(50);
        result.Sku.ShouldBe("CHAIR-ERG-001");
        result.Description.ShouldBeNull();
    }

    [Fact]
    public async Task CreateAsync_Should_Throw_When_Sku_Already_Exists()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productManager.CreateAsync("Product A", 10m, 10, "DUPLICATE-SKU");
            await _productRepository.InsertAsync(product);
        });

        var exception = await Should.ThrowAsync<BusinessException>(
            () => WithUnitOfWorkAsync(
                () => _productManager.CreateAsync("Product B", 20m, 20, "DUPLICATE-SKU")
            )
        );

        exception.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductSkuAlreadyExists);
    }

    [Fact]
    public async Task UpdateAsync_Should_Update_All_Fields()
    {
        var productId = Guid.Empty;

        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productManager.CreateAsync("Old Name", 10m, 10, "UPD-SKU-001");
            await _productRepository.InsertAsync(product);
            productId = product.Id;
        });

        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productRepository.GetAsync(productId);
            await _productManager.UpdateAsync(product, "New Name", "New description", 99.99m, 200, "UPD-SKU-001");
            await _productRepository.UpdateAsync(product);
        });

        var updated = await _productRepository.GetAsync(productId);
        updated.Name.ShouldBe("New Name");
        updated.Description.ShouldBe("New description");
        updated.Price.ShouldBe(99.99m);
        updated.StockQuantity.ShouldBe(200);
    }

    [Fact]
    public async Task ChangeSkuAsync_Should_Change_Sku_When_New_Sku_Is_Unique()
    {
        var productId = Guid.Empty;

        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productManager.CreateAsync("Widget", 5m, 10, "OLD-SKU");
            await _productRepository.InsertAsync(product);
            productId = product.Id;
        });

        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productRepository.GetAsync(productId);
            await _productManager.ChangeSkuAsync(product, "NEW-SKU");
            await _productRepository.UpdateAsync(product);
        });

        var result = await _productRepository.GetAsync(productId);
        result.Sku.ShouldBe("NEW-SKU");
    }

    [Fact]
    public async Task ChangeSkuAsync_Should_Be_NoOp_When_Sku_Is_Unchanged()
    {
        var productId = Guid.Empty;

        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productManager.CreateAsync("Gadget", 15m, 5, "SAME-SKU");
            await _productRepository.InsertAsync(product);
            productId = product.Id;
        });

        // Should not throw
        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productRepository.GetAsync(productId);
            await _productManager.ChangeSkuAsync(product, "SAME-SKU");
        });

        var result = await _productRepository.GetAsync(productId);
        result.Sku.ShouldBe("SAME-SKU");
    }

    [Fact]
    public async Task ChangeSkuAsync_Should_Throw_When_New_Sku_Is_Already_Taken()
    {
        var product2Id = Guid.Empty;

        await WithUnitOfWorkAsync(async () =>
        {
            var p1 = await _productManager.CreateAsync("Product 1", 10m, 10, "TAKEN-SKU");
            await _productRepository.InsertAsync(p1);
            var p2 = await _productManager.CreateAsync("Product 2", 20m, 20, "OTHER-SKU");
            await _productRepository.InsertAsync(p2);
            product2Id = p2.Id;
        });

        var exception = await Should.ThrowAsync<BusinessException>(
            () => WithUnitOfWorkAsync(async () =>
            {
                var product = await _productRepository.GetAsync(product2Id);
                await _productManager.ChangeSkuAsync(product, "TAKEN-SKU");
            })
        );

        exception.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductSkuAlreadyExists);
    }

    [Fact]
    public async Task UpdateStockQuantityAsync_Should_Update_Stock()
    {
        var productId = Guid.Empty;

        await WithUnitOfWorkAsync(async () =>
        {
            var product = await _productManager.CreateAsync("Item", 10m, 50, "STOCK-SKU");
            await _productRepository.InsertAsync(product);
            productId = product.Id;
        });

        await WithUnitOfWorkAsync(async () =>
        {
            await _productManager.UpdateStockQuantityAsync(productId, 150);
        });

        var result = await _productRepository.GetAsync(productId);
        result.StockQuantity.ShouldBe(150);
    }
}
