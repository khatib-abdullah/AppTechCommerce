using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.Products;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace AppTechCommerce.EntityFrameworkCore;

public class ProductRepository
    : EfCoreRepository<AppTechCommerceDbContext, Product, Guid>, IProductRepository
{
    public ProductRepository(IDbContextProvider<AppTechCommerceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<bool> IsSkuExistsAsync(
        string sku,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        var query = dbSet.Where(p => p.Sku == sku);

        if (excludeId.HasValue)
        {
            query = query.Where(p => p.Id != excludeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<HashSet<string>> GetAllSkusAsync(CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        var skus = await dbSet.Select(p => p.Sku).ToListAsync(cancellationToken);
        return new HashSet<string>(skus, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<List<Product>> SearchByNameAsync(
        string term,
        int maxResults = 10,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var dbSet = await GetDbSetAsync();

        // On PostgreSQL: ILIKE with GIN pg_trgm index — index-accelerated, case-insensitive.
        // On other providers (e.g. SQLite in tests): case-insensitive Contains fallback.
        IQueryable<Product> query = dbContext.Database.IsNpgsql()
            ? dbSet.Where(p => EF.Functions.ILike(p.Name, $"%{term}%"))
            : dbSet.Where(p => p.Name.ToLower().Contains(term.ToLower()));

        return await query
            .OrderBy(p => p.Name)
            .Take(maxResults)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> TryDecrementStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        var affected = await dbSet
            .Where(p => p.Id == productId && p.StockQuantity >= quantity)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity - quantity), cancellationToken);
        return affected > 0;
    }

    public async Task RestoreStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        await dbSet
            .Where(p => p.Id == productId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity + quantity), cancellationToken);
    }
}
