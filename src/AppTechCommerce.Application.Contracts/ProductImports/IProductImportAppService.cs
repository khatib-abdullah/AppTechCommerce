using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.Products.Dtos;
using Volo.Abp.Application.Services;

namespace AppTechCommerce.ProductImports;

public interface IProductImportAppService : IApplicationService
{
    Task<ProductImportCsvResultDto> ImportCsvAsync(Stream csvStream, string fileName, string? userId, CancellationToken cancellationToken = default);
    Task<ProductImportJobStatusDto> GetImportJobAsync(Guid jobId);
}
