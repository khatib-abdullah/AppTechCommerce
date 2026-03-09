using System;
using System.Threading.Tasks;
using AppTechCommerce.Products.Dtos;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Modularity;
using Xunit;

namespace AppTechCommerce.Products;

public abstract class ProductAppService_Tests<TStartupModule> : AppTechCommerceApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly IProductAppService _productAppService;

    protected ProductAppService_Tests()
    {
        _productAppService = GetRequiredService<IProductAppService>();
    }

    [Fact]
    public async Task CreateAsync_Should_Create_And_Return_Product()
    {
        var result = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Mechanical Keyboard",
            Price = 149.99m,
            StockQuantity = 25,
            Sku = "KB-MECH-001"
        });

        result.Id.ShouldNotBe(Guid.Empty);
        result.Name.ShouldBe("Mechanical Keyboard");
        result.Price.ShouldBe(149.99m);
        result.StockQuantity.ShouldBe(25);
        result.Sku.ShouldBe("KB-MECH-001");
    }

    [Fact]
    public async Task CreateAsync_Should_Throw_When_Sku_Is_Duplicate()
    {
        await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Product A", Price = 10m, StockQuantity = 10, Sku = "DUP-SKU"
        });

        var exception = await Should.ThrowAsync<BusinessException>(
            () => _productAppService.CreateAsync(new CreateProductDto
            {
                Name = "Product B", Price = 20m, StockQuantity = 20, Sku = "DUP-SKU"
            })
        );

        exception.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductSkuAlreadyExists);
    }

    [Fact]
    public async Task GetAsync_Should_Return_Product()
    {
        var created = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Monitor", Price = 399.99m, StockQuantity = 10, Sku = "MON-001"
        });

        var result = await _productAppService.GetAsync(created.Id);

        result.Id.ShouldBe(created.Id);
        result.Name.ShouldBe("Monitor");
        result.Sku.ShouldBe("MON-001");
    }

    [Fact]
    public async Task GetListAsync_Should_Return_Paged_Products()
    {
        await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Product 1", Price = 10m, StockQuantity = 1, Sku = "LIST-SKU-001"
        });
        await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Product 2", Price = 20m, StockQuantity = 2, Sku = "LIST-SKU-002"
        });

        var result = await _productAppService.GetListAsync(new GetProductsInput
        {
            MaxResultCount = 10
        });

        result.TotalCount.ShouldBeGreaterThanOrEqualTo(2);
        result.Items.ShouldContain(p => p.Sku == "LIST-SKU-001");
        result.Items.ShouldContain(p => p.Sku == "LIST-SKU-002");
    }

    [Fact]
    public async Task UpdateAsync_Should_Update_Product()
    {
        var created = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Old Name", Price = 50m, StockQuantity = 5, Sku = "UPD-SKU-001"
        });

        var result = await _productAppService.UpdateAsync(created.Id, new UpdateProductDto
        {
            Name = "New Name",
            Description = "Updated description",
            Price = 75.50m,
            StockQuantity = 10,
            Sku = "UPD-SKU-001"
        });

        result.Name.ShouldBe("New Name");
        result.Description.ShouldBe("Updated description");
        result.Price.ShouldBe(75.50m);
        result.StockQuantity.ShouldBe(10);
    }

    [Fact]
    public async Task DeleteAsync_Should_Delete_Product()
    {
        var created = await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "To Delete", Price = 10m, StockQuantity = 1, Sku = "DEL-SKU-001"
        });

        await _productAppService.DeleteAsync(created.Id);

        await Should.ThrowAsync<EntityNotFoundException>(
            () => _productAppService.GetAsync(created.Id)
        );
    }
}
