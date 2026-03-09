using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace AppTechCommerce.Products;

public interface IProductRepository : IRepository<Product, Guid>
{
    Task<bool> IsSkuExistsAsync(string sku, Guid? excludeId = null, CancellationToken cancellationToken = default);
}
