using System.Collections.Generic;

namespace AppTechCommerce.Products;

public static class ProductValidator
{
    public static ProductValidationError? ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return new ProductValidationError(AppTechCommerceDomainErrorCodes.ProductNameRequired);
        if (name.Length > ProductConsts.MaxNameLength)
            return new ProductValidationError(AppTechCommerceDomainErrorCodes.ProductNameTooLong,
                new Dictionary<string, object> { ["MaxLength"] = ProductConsts.MaxNameLength });
        return null;
    }

    public static ProductValidationError? ValidateSku(string? sku)
    {
        if (string.IsNullOrWhiteSpace(sku))
            return new ProductValidationError(AppTechCommerceDomainErrorCodes.ProductSkuRequired);
        if (sku.Length > ProductConsts.MaxSkuLength)
            return new ProductValidationError(AppTechCommerceDomainErrorCodes.ProductSkuTooLong,
                new Dictionary<string, object> { ["MaxLength"] = ProductConsts.MaxSkuLength });
        return null;
    }

    public static ProductValidationError? ValidatePrice(decimal price)
    {
        if (price < ProductConsts.MinPrice)
            return new ProductValidationError(AppTechCommerceDomainErrorCodes.ProductPriceTooLow,
                new Dictionary<string, object> { ["MinPrice"] = ProductConsts.MinPrice });
        return null;
    }

    public static ProductValidationError? ValidateStockQuantity(int stockQuantity)
    {
        if (stockQuantity < 0)
            return new ProductValidationError(AppTechCommerceDomainErrorCodes.ProductStockNegative);
        return null;
    }

    public static ProductValidationError? ValidateDescription(string? description)
    {
        if (description is not null && description.Length > ProductConsts.MaxDescriptionLength)
            return new ProductValidationError(AppTechCommerceDomainErrorCodes.ProductDescriptionTooLong,
                new Dictionary<string, object> { ["MaxLength"] = ProductConsts.MaxDescriptionLength });
        return null;
    }

    public static IReadOnlyList<ProductValidationError> ValidateAll(
        string? name,
        decimal price,
        int stockQuantity,
        string? sku,
        string? description)
    {
        var errors = new List<ProductValidationError>();

        AddIfError(errors, ValidateName(name));
        AddIfError(errors, ValidateSku(sku));
        AddIfError(errors, ValidatePrice(price));
        AddIfError(errors, ValidateStockQuantity(stockQuantity));
        AddIfError(errors, ValidateDescription(description));

        return errors;
    }

    private static void AddIfError(List<ProductValidationError> errors, ProductValidationError? error)
    {
        if (error is not null) errors.Add(error);
    }
}
