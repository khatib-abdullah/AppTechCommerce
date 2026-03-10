using System;
using System.Threading.Tasks;
using AppTechCommerce.Products;
using AppTechCommerce.Products.Dtos;
using Shouldly;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Modularity;
using Xunit;

namespace AppTechCommerce.ProductImports;

public abstract class ProductImportAppService_Tests<TStartupModule> : AppTechCommerceApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{
    private readonly IProductImportAppService _appService;
    private readonly IRepository<ProductImportJob, Guid> _jobRepository;
    private readonly IProductImportErrorRepository _errorRepository;
    private readonly IGuidGenerator _guidGenerator;

    protected ProductImportAppService_Tests()
    {
        _appService = GetRequiredService<IProductImportAppService>();
        _jobRepository = GetRequiredService<IRepository<ProductImportJob, Guid>>();
        _errorRepository = GetRequiredService<IProductImportErrorRepository>();
        _guidGenerator = GetRequiredService<IGuidGenerator>();
    }

    private Task<ProductImportJob> CreateJobAsync(Guid? jobId = null)
    {
        var job = new ProductImportJob(
            jobId ?? _guidGenerator.Create(),
            "products.csv",
            "blob-name",
            userId: null);

        return _jobRepository.InsertAsync(job, autoSave: true);
    }

    private Task<ProductImportError> CreateErrorAsync(Guid jobId, int lineNumber = 2)
    {
        return _errorRepository.InsertAsync(
            new ProductImportError(_guidGenerator.Create(), jobId, lineNumber, "bad,row", "Some error"),
            autoSave: true);
    }

    [Fact]
    public async Task GetImportJobAsync_Should_Return_Job_Fields()
    {
        var job = await CreateJobAsync();

        var result = await _appService.GetImportJobAsync(job.Id);

        result.JobId.ShouldBe(job.Id);
        result.FileName.ShouldBe("products.csv");
        result.Status.ShouldBe(ProductImportStatus.Queued);
    }

    [Fact]
    public async Task GetImportJobAsync_Should_Return_Empty_Errors_When_None_Exist()
    {
        var job = await CreateJobAsync();

        var result = await _appService.GetImportJobAsync(job.Id);

        result.Errors.ShouldBeEmpty();
        result.FailureCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetImportJobAsync_Should_Return_Errors_For_Job()
    {
        var job = await CreateJobAsync();
        await CreateErrorAsync(job.Id, lineNumber: 3);
        await CreateErrorAsync(job.Id, lineNumber: 7);

        var result = await _appService.GetImportJobAsync(job.Id);

        result.Errors.Count.ShouldBe(2);
        result.Errors.ShouldContain(e => e.LineNumber == 3);
        result.Errors.ShouldContain(e => e.LineNumber == 7);
    }

    [Fact]
    public async Task GetImportJobAsync_FailureCount_Should_Match_Errors_Count()
    {
        var job = await CreateJobAsync();
        await CreateErrorAsync(job.Id);
        await CreateErrorAsync(job.Id);
        await CreateErrorAsync(job.Id);

        var result = await _appService.GetImportJobAsync(job.Id);

        result.FailureCount.ShouldBe(result.Errors.Count);
        result.FailureCount.ShouldBe(3);
    }

    [Fact]
    public async Task GetImportJobAsync_Should_Not_Return_Errors_From_Other_Jobs()
    {
        var job1 = await CreateJobAsync();
        var job2 = await CreateJobAsync();

        await CreateErrorAsync(job2.Id);

        var result = await _appService.GetImportJobAsync(job1.Id);

        result.Errors.ShouldBeEmpty();
        result.FailureCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetImportJobAsync_Should_Throw_For_Unknown_Job()
    {
        await Should.ThrowAsync<EntityNotFoundException>(
            () => _appService.GetImportJobAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetImportJobAsync_FailureCount_Reflects_Live_Errors_During_Processing()
    {
        // Simulate a job that is still Processing (FailureCount on the entity is 0)
        // but errors have already been written to the DB mid-run.
        var jobId = _guidGenerator.Create();
        var job = new ProductImportJob(jobId, "live.csv", "blob", userId: null);
        job.Start(); // Status = Processing, FailureCount = 0
        await _jobRepository.InsertAsync(job, autoSave: true);

        await CreateErrorAsync(jobId);
        await CreateErrorAsync(jobId);

        var result = await _appService.GetImportJobAsync(jobId);

        result.Status.ShouldBe(ProductImportStatus.Processing);
        result.FailureCount.ShouldBe(2); // derived from live errors, not job.FailureCount
        result.Errors.Count.ShouldBe(2);
    }
}
