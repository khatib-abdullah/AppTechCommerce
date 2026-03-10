using System;
using System.Threading.Tasks;
using AppTechCommerce.Products.Dtos;
using AppTechCommerce.Settings;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Modularity;
using Volo.Abp.SettingManagement;
using Xunit;

namespace AppTechCommerce.Products;

public abstract class ProductAppService_Tests<TStartupModule> : AppTechCommerceApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly IProductAppService _productAppService;
    private readonly ISettingManager _settingManager;

    protected ProductAppService_Tests()
    {
        _productAppService = GetRequiredService<IProductAppService>();
        _settingManager = GetRequiredService<ISettingManager>();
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

    // --- Autocomplete ---

    [Fact]
    public async Task AutocompleteAsync_Should_Throw_When_Term_Below_Min_Length()
    {
        // default MinTermLength = 3
        await Should.ThrowAsync<UserFriendlyException>(
            () => _productAppService.AutocompleteAsync("ab")
        );
    }

    [Fact]
    public async Task AutocompleteAsync_Should_Return_Matching_Products()
    {
        await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Nike Air Max", Price = 120m, StockQuantity = 10, Sku = "AC-NIKE-001"
        });
        await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Adidas Ultraboost", Price = 150m, StockQuantity = 5, Sku = "AC-ADID-001"
        });

        var results = await _productAppService.AutocompleteAsync("nik");

        results.ShouldNotBeEmpty();
        results.ShouldContain(p => p.Name == "Nike Air Max");
        results.ShouldNotContain(p => p.Name == "Adidas Ultraboost");
    }

    [Fact]
    public async Task AutocompleteAsync_Should_Be_Case_Insensitive()
    {
        await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Samsung Galaxy", Price = 999m, StockQuantity = 3, Sku = "AC-SAM-001"
        });

        var results = await _productAppService.AutocompleteAsync("SAMS");

        results.ShouldContain(p => p.Name == "Samsung Galaxy");
    }

    [Fact]
    public async Task AutocompleteAsync_Should_Match_Infix()
    {
        await _productAppService.CreateAsync(new CreateProductDto
        {
            Name = "Apple MacBook Pro", Price = 2499m, StockQuantity = 2, Sku = "AC-MAC-001"
        });

        // infix — "Book" is in the middle of "MacBook"
        var results = await _productAppService.AutocompleteAsync("Book");

        results.ShouldContain(p => p.Name == "Apple MacBook Pro");
    }

    [Fact]
    public async Task AutocompleteAsync_Should_Return_Empty_When_No_Match()
    {
        var results = await _productAppService.AutocompleteAsync("xyznotfound");

        results.ShouldBeEmpty();
    }

    [Fact]
    public async Task AutocompleteAsync_Should_Respect_MinTermLength_Setting()
    {
        await _settingManager.SetGlobalAsync(AppTechCommerceSettings.Autocomplete.MinTermLength, "5");

        // 4 chars — now below the new minimum of 5
        var ex = await Should.ThrowAsync<UserFriendlyException>(
            () => _productAppService.AutocompleteAsync("abcd")
        );

        ex.Message.ShouldContain("5");
    }

    [Fact]
    public async Task AutocompleteAsync_Should_Return_At_Most_10_Results()
    {
        for (var i = 1; i <= 15; i++)
        {
            await _productAppService.CreateAsync(new CreateProductDto
            {
                Name = $"Laptop Model {i:D2}",
                Price = 500m + i,
                StockQuantity = 1,
                Sku = $"AC-LAP-{i:D3}"
            });
        }

        var results = await _productAppService.AutocompleteAsync("Laptop");

        results.Count.ShouldBeLessThanOrEqualTo(10);
    }
}
