using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace AppTechCommerce.Products;

public interface IProductRepository : IRepository<Product, Guid>
{
    Task<bool> IsSkuExistsAsync(string sku, Guid? excludeId = null, CancellationToken cancellationToken = default);

    Task<HashSet<string>> GetAllSkusAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Full-text trigram search on product names.
    /// Backed by a GIN pg_trgm index — not a sequential LIKE scan.
    /// </summary>
    Task<List<Product>> SearchByNameAsync(string term, int maxResults = 10, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically decrements stock: UPDATE WHERE StockQuantity >= quantity.
    /// Returns false (no change) if stock is insufficient.
    /// </summary>
    Task<bool> TryDecrementStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically restores (increments) stock for a product.
    /// </summary>
    Task RestoreStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
}
