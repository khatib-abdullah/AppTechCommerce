using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace AppTechCommerce.ProductImports;

public interface IProductImportErrorRepository : IRepository<ProductImportError, Guid>
{
    Task<List<ProductImportError>> GetByJobIdAsync(Guid jobId, CancellationToken cancellationToken = default);

    Task<List<ProductImportError>> GetPagedByJobIdAsync(Guid jobId, int skipCount, int maxResultCount, CancellationToken cancellationToken = default);
}
