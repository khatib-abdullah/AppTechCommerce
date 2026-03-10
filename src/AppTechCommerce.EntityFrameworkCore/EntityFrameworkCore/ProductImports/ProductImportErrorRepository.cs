using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.ProductImports;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace AppTechCommerce.EntityFrameworkCore;

public class ProductImportErrorRepository
    : EfCoreRepository<AppTechCommerceDbContext, ProductImportError, Guid>, IProductImportErrorRepository
{
    public ProductImportErrorRepository(IDbContextProvider<AppTechCommerceDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<ProductImportError>> GetByJobIdAsync(
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        return await dbSet
            .AsNoTracking()
            .Where(e => e.JobId == jobId)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ProductImportError>> GetPagedByJobIdAsync(
        Guid jobId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        var dbSet = await GetDbSetAsync();
        return await dbSet
            .AsNoTracking()
            .Where(e => e.JobId == jobId)
            .OrderBy(e => e.LineNumber)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(cancellationToken);
    }

}
