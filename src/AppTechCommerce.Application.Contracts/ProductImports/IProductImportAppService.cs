using System;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.Products.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace AppTechCommerce.ProductImports;

public interface IProductImportAppService : IApplicationService
{
    Task<ProductImportCsvResultDto> ImportCsvAsync(byte[] csvBytes, string fileName, string? userId, CancellationToken cancellationToken = default);
    Task<ProductImportCsvResultDto> ImportFromGoogleDriveAsync(ImportFromGoogleDriveInput input, string? userId, CancellationToken cancellationToken = default);
    Task<ProductImportJobStatusDto> GetImportJobAsync(Guid jobId);
    Task<PagedResultDto<ImportJobErrorDto>> GetImportJobErrorsAsync(Guid jobId, PagedResultRequestDto input);
}
