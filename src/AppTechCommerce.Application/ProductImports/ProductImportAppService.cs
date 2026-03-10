using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppTechCommerce.Permissions;
using AppTechCommerce.Products.Dtos;
using AppTechCommerce.Settings;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BlobStoring;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Settings;
using Volo.Abp.Uow;

namespace AppTechCommerce.ProductImports;

[RemoteService(IsEnabled = false)]
[Authorize(AppTechCommercePermissions.Products.Default)]
public class ProductImportAppService : AppTechCommerceAppService, IProductImportAppService
{
    private readonly IRepository<ProductImportJob, Guid> _importJobRepository;
    private readonly IProductImportErrorRepository _importErrorRepository;
    private readonly IBackgroundJobManager _backgroundJobManager;
    private readonly IBlobContainer<CsvImportContainer> _blobContainer;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly GoogleDriveDownloader _googleDriveDownloader;
    private readonly ISettingProvider _settingProvider;

    public ProductImportAppService(
        IRepository<ProductImportJob, Guid> importJobRepository,
        IProductImportErrorRepository importErrorRepository,
        IBackgroundJobManager backgroundJobManager,
        IBlobContainer<CsvImportContainer> blobContainer,
        IUnitOfWorkManager unitOfWorkManager,
        GoogleDriveDownloader googleDriveDownloader,
        ISettingProvider settingProvider)
    {
        _importJobRepository  = importJobRepository;
        _importErrorRepository = importErrorRepository;
        _backgroundJobManager = backgroundJobManager;
        _blobContainer        = blobContainer;
        _unitOfWorkManager    = unitOfWorkManager;
        _googleDriveDownloader = googleDriveDownloader;
        _settingProvider      = settingProvider;
    }

    [Authorize(AppTechCommercePermissions.Products.Default)]
    public virtual async Task<ProductImportJobStatusDto> GetImportJobAsync(Guid jobId)
    {
        var job = await _importJobRepository.GetAsync(jobId);

        return new ProductImportJobStatusDto
        {
            JobId        = job.Id,
            FileName     = job.FileName,
            Status       = job.Status,
            TotalLines   = job.TotalLines,
            SuccessCount = job.SuccessCount,
            FailureCount = job.FailureCount,
            CompletedAt  = job.CompletedAt
        };
    }

    [Authorize(AppTechCommercePermissions.Products.Default)]
    public virtual async Task<PagedResultDto<ImportJobErrorDto>> GetImportJobErrorsAsync(
        Guid jobId, PagedResultRequestDto input)
    {
        var job    = await _importJobRepository.GetAsync(jobId);
        var errors = await _importErrorRepository.GetPagedByJobIdAsync(
            jobId, input.SkipCount, input.MaxResultCount);

        return new PagedResultDto<ImportJobErrorDto>(
            job.FailureCount,
            errors.Select(e => new ImportJobErrorDto
            {
                JobId        = e.JobId,
                LineNumber   = e.LineNumber,
                RawLine      = e.RawLine,
                ErrorMessage = e.ErrorMessage
            }).ToList()
        );
    }

    [Authorize(AppTechCommercePermissions.Products.Create)]
    public virtual async Task<ProductImportCsvResultDto> ImportFromGoogleDriveAsync(
        ImportFromGoogleDriveInput input,
        string? userId,
        CancellationToken cancellationToken = default)
    {
        var (csvBytes, fileName) = await _googleDriveDownloader.DownloadAsync(
            input.FileIdOrUrl, cancellationToken);

        var maxSizeStr = await _settingProvider.GetOrNullAsync(AppTechCommerceSettings.ProductImport.MaxFileSizeBytes);
        var maxSize = long.TryParse(maxSizeStr, out var parsed) ? parsed : 1L * 1024 * 1024 * 1024;

        if (csvBytes.Length > maxSize)
            throw new BusinessException(AppTechCommerceDomainErrorCodes.ProductImportFileTooLarge)
                .WithData("FileSize", csvBytes.Length)
                .WithData("MaxSize", maxSize);

        return await ImportCsvAsync(csvBytes, fileName, userId, cancellationToken);
    }

    [Authorize(AppTechCommercePermissions.Products.Create)]
    public virtual async Task<ProductImportCsvResultDto> ImportCsvAsync(
        byte[] csvBytes,
        string fileName,
        string? userId,
        CancellationToken cancellationToken = default)
    {
        var jobId    = GuidGenerator.Create();
        var blobName = jobId.ToString();

        using var blobStream = new MemoryStream(csvBytes);
        await _blobContainer.SaveAsync(blobName, blobStream, overrideExisting: true);

        var job = new ProductImportJob(jobId, fileName, blobName, userId);
        await _importJobRepository.InsertAsync(job, autoSave: true, cancellationToken: cancellationToken);

        _unitOfWorkManager.Current?.OnCompleted(async () =>
            await _backgroundJobManager.EnqueueAsync(new ProductImportJobArgs { JobId = job.Id }));

        return new ProductImportCsvResultDto { JobId = job.Id };
    }
}
