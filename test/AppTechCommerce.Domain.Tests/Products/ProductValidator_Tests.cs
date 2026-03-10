using AppTechCommerce.Products;
using Shouldly;
using Xunit;

namespace AppTechCommerce.Products;

public class ProductValidator_Tests
{
    // --- Name ---

    [Fact]
    public void ValidateName_Should_Return_Error_When_Null()
    {
        var error = ProductValidator.ValidateName(null);
        error.ShouldNotBeNull();
        error.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductNameRequired);
    }

    [Fact]
    public void ValidateName_Should_Return_Error_When_Whitespace()
    {
        var error = ProductValidator.ValidateName("   ");
        error.ShouldNotBeNull();
        error.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductNameRequired);
    }

    [Fact]
    public void ValidateName_Should_Return_Error_When_Too_Long()
    {
        var error = ProductValidator.ValidateName(new string('a', ProductConsts.MaxNameLength + 1));
        error.ShouldNotBeNull();
        error.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductNameTooLong);
        error.Data!["MaxLength"].ShouldBe(ProductConsts.MaxNameLength);
    }

    [Fact]
    public void ValidateName_Should_Return_Null_For_Valid_Name()
    {
        ProductValidator.ValidateName("Valid Name").ShouldBeNull();
    }

    [Fact]
    public void ValidateName_Should_Accept_Exactly_Max_Length()
    {
        ProductValidator.ValidateName(new string('a', ProductConsts.MaxNameLength)).ShouldBeNull();
    }

    // --- SKU ---

    [Fact]
    public void ValidateSku_Should_Return_Error_When_Null()
    {
        var error = ProductValidator.ValidateSku(null);
        error.ShouldNotBeNull();
        error.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductSkuRequired);
    }

    [Fact]
    public void ValidateSku_Should_Return_Error_When_Whitespace()
    {
        var error = ProductValidator.ValidateSku("  ");
        error.ShouldNotBeNull();
        error.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductSkuRequired);
    }

    [Fact]
    public void ValidateSku_Should_Return_Error_When_Too_Long()
    {
        var error = ProductValidator.ValidateSku(new string('X', ProductConsts.MaxSkuLength + 1));
        error.ShouldNotBeNull();
        error.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductSkuTooLong);
        error.Data!["MaxLength"].ShouldBe(ProductConsts.MaxSkuLength);
    }

    [Fact]
    public void ValidateSku_Should_Return_Null_For_Valid_Sku()
    {
        ProductValidator.ValidateSku("SKU-001").ShouldBeNull();
    }

    // --- Price ---

    [Fact]
    public void ValidatePrice_Should_Return_Error_When_Zero()
    {
        var error = ProductValidator.ValidatePrice(0m);
        error.ShouldNotBeNull();
        error.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductPriceTooLow);
        error.Data!["MinPrice"].ShouldBe(ProductConsts.MinPrice);
    }

    [Fact]
    public void ValidatePrice_Should_Return_Error_When_Negative()
    {
        var error = ProductValidator.ValidatePrice(-5m);
        error.ShouldNotBeNull();
        error.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductPriceTooLow);
    }

    [Fact]
    public void ValidatePrice_Should_Return_Null_For_Minimum_Price()
    {
        ProductValidator.ValidatePrice(ProductConsts.MinPrice).ShouldBeNull();
    }

    [Fact]
    public void ValidatePrice_Should_Return_Null_For_Valid_Price()
    {
        ProductValidator.ValidatePrice(99.99m).ShouldBeNull();
    }

    // --- StockQuantity ---

    [Fact]
    public void ValidateStockQuantity_Should_Return_Error_When_Negative()
    {
        var error = ProductValidator.ValidateStockQuantity(-1);
        error.ShouldNotBeNull();
        error.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductStockNegative);
    }

    [Fact]
    public void ValidateStockQuantity_Should_Return_Null_For_Zero()
    {
        ProductValidator.ValidateStockQuantity(0).ShouldBeNull();
    }

    [Fact]
    public void ValidateStockQuantity_Should_Return_Null_For_Positive()
    {
        ProductValidator.ValidateStockQuantity(100).ShouldBeNull();
    }

    // --- Description ---

    [Fact]
    public void ValidateDescription_Should_Return_Null_For_Null_Description()
    {
        ProductValidator.ValidateDescription(null).ShouldBeNull();
    }

    [Fact]
    public void ValidateDescription_Should_Return_Null_For_Empty_String()
    {
        ProductValidator.ValidateDescription(string.Empty).ShouldBeNull();
    }

    [Fact]
    public void ValidateDescription_Should_Return_Error_When_Too_Long()
    {
        var error = ProductValidator.ValidateDescription(new string('d', ProductConsts.MaxDescriptionLength + 1));
        error.ShouldNotBeNull();
        error.Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductDescriptionTooLong);
        error.Data!["MaxLength"].ShouldBe(ProductConsts.MaxDescriptionLength);
    }

    [Fact]
    public void ValidateDescription_Should_Return_Null_For_Valid_Description()
    {
        ProductValidator.ValidateDescription("A valid description.").ShouldBeNull();
    }

    // --- ValidateAll ---

    [Fact]
    public void ValidateAll_Should_Return_All_Errors_When_Everything_Invalid()
    {
        // null name, null sku, zero price, negative stock
        var errors = ProductValidator.ValidateAll(null, 0m, -1, null, null);
        errors.Count.ShouldBe(4);
        errors.ShouldContain(e => e.Code == AppTechCommerceDomainErrorCodes.ProductNameRequired);
        errors.ShouldContain(e => e.Code == AppTechCommerceDomainErrorCodes.ProductSkuRequired);
        errors.ShouldContain(e => e.Code == AppTechCommerceDomainErrorCodes.ProductPriceTooLow);
        errors.ShouldContain(e => e.Code == AppTechCommerceDomainErrorCodes.ProductStockNegative);
    }

    [Fact]
    public void ValidateAll_Should_Return_Empty_For_Valid_Data()
    {
        var errors = ProductValidator.ValidateAll("Laptop", 999.99m, 50, "LAP-001", null);
        errors.ShouldBeEmpty();
    }

    [Fact]
    public void ValidateAll_Should_Return_Single_Error_For_Single_Invalid_Field()
    {
        var errors = ProductValidator.ValidateAll("Laptop", 999.99m, 50, null, null);
        errors.Count.ShouldBe(1);
        errors[0].Code.ShouldBe(AppTechCommerceDomainErrorCodes.ProductSkuRequired);
    }
}
