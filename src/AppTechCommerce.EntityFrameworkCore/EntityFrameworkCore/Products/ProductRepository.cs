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
}
