using System;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.Products.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Validation;

namespace AppTechCommerce.ProductImports;

public interface IProductImportAppService : IApplicationService
{
    [DisableValidation]
    Task<ProductImportCsvResultDto> ImportCsvAsync(byte[] csvBytes, string fileName, string? userId, CancellationToken cancellationToken = default);
    Task<ProductImportJobStatusDto> GetImportJobAsync(Guid jobId);
}
