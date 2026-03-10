using System;
using System.IO;
using System.Threading.Tasks;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BlobStoring;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Timing;

namespace AppTechCommerce.ProductImports;

public class ProductImportJobWorker : AsyncBackgroundJob<ProductImportJobArgs>, ITransientDependency
{
    private readonly IRepository<ProductImportJob, Guid> _jobRepository;
    private readonly ILocalEventBus _eventBus;
    private readonly IClock _clock;
    private readonly IBlobContainer<CsvImportContainer> _blobContainer;
    private readonly ProductImportProcessor _processor;

    public ProductImportJobWorker(
        IRepository<ProductImportJob, Guid> jobRepository,
        ILocalEventBus eventBus,
        IClock clock,
        IBlobContainer<CsvImportContainer> blobContainer,
        ProductImportProcessor processor)
    {
        _jobRepository = jobRepository;
        _eventBus = eventBus;
        _clock = clock;
        _blobContainer = blobContainer;
        _processor = processor;
    }

    public override async Task ExecuteAsync(ProductImportJobArgs args)
    {
        // Guard 1: stale Hangfire job (DB row missing) — skip silently
        var job = await _jobRepository.FindAsync(args.JobId);
        if (job is null) return;

        // Guard 2: idempotency — skip if already in a terminal state from a prior attempt
        if (job.Status is ProductImportStatus.Completed
                       or ProductImportStatus.CompletedWithErrors
                       or ProductImportStatus.Failed)
            return;

        job.Start();
        await _jobRepository.UpdateAsync(job, autoSave: true);

        var blobName = job.BlobName;
        ImportResult result;

        try
        {
            Stream blobStream;
            try
            {
                blobStream = await _blobContainer.GetAsync(blobName);
            }
            catch (Exception)
            {
                // Guard 3: blob missing (deleted on a prior attempt) — mark failed, no retry
                job.MarkFailed(_clock.Now);
                await _jobRepository.UpdateAsync(job, autoSave: true);
                return;
            }

            await using (blobStream)
                result = await _processor.ProcessAsync(blobStream, job.Id);

            job.Complete(result.TotalLines, result.SuccessCount, result.FailureCount, _clock.Now);
            await _jobRepository.UpdateAsync(job, autoSave: true);
        }
        catch (Exception)
        {
            job.MarkFailed(_clock.Now);
            await _jobRepository.UpdateAsync(job, autoSave: true);
            throw;
        }
        finally
        {
            // Guard 4: BlobName is cleared by Complete()/MarkFailed() — skip delete if already gone
            if (!string.IsNullOrWhiteSpace(blobName))
                await _blobContainer.DeleteAsync(blobName);
        }

        await _eventBus.PublishAsync(new ProductImportCompletedEvent
        {
            JobId        = job.Id,
            UserId       = job.UserId,
            SuccessCount = result.SuccessCount,
            FailureCount = result.FailureCount
        });
    }
}
