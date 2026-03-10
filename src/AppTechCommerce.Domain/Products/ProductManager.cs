using System;
using System.Threading.Tasks;
using Volo.Abp;

namespace AppTechCommerce.Products;

public class ProductManager : AppTechCommerceDomainService
{
    private readonly IProductRepository _productRepository;

    public ProductManager(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public virtual async Task<Product> CreateAsync(
        string name,
        decimal price,
        int stockQuantity,
        string sku,
        string? description = null)
    {
        await EnsureSkuUniqueAsync(sku);

        return new Product(
            GuidGenerator.Create(),
            name,
            price,
            stockQuantity,
            sku,
            description
        );
    }

    public virtual async Task UpdateAsync(
        Product product,
        string name,
        string? description,
        decimal price,
        int stockQuantity,
        string sku)
    {
        product.SetName(name);
        product.SetDescription(description);
        product.SetPrice(price);
        product.SetStockQuantity(stockQuantity);
        await ChangeSkuAsync(product, sku);
    }

    public virtual async Task UpdateStockQuantityAsync(Guid productId, int stockQuantity)
    {
        var product = await _productRepository.GetAsync(productId);
        product.SetStockQuantity(stockQuantity);
        await _productRepository.UpdateAsync(product);
    }

    public virtual async Task ChangeSkuAsync(Product product, string newSku)
    {
        var error = ProductValidator.ValidateSku(newSku);
        if (error is not null) throw error.ToBusinessException();

        if (string.Equals(product.Sku, newSku, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await EnsureSkuUniqueAsync(newSku, excludeId: product.Id);
        product.SetSku(newSku);
    }

    /// <summary>
    /// Creates a Product without a DB uniqueness check.
    /// Caller must guarantee SKU uniqueness (e.g. via <see cref="IProductRepository.GetExistingSkusAsync"/>).
    /// </summary>
    public virtual Product CreateForBulk(
        string name,
        decimal price,
        int stockQuantity,
        string sku,
        string? description = null)
    {
        return new Product(GuidGenerator.Create(), name, price, stockQuantity, sku, description);
    }

    protected virtual async Task EnsureSkuUniqueAsync(string sku, Guid? excludeId = null)
    {
        if (await _productRepository.IsSkuExistsAsync(sku, excludeId))
        {
            throw new BusinessException(AppTechCommerceDomainErrorCodes.ProductSkuAlreadyExists)
                .WithData("Sku", sku);
        }
    }
}
