using System;
using System.Threading.Tasks;
using AppTechCommerce.Products;
using AppTechCommerce.Products.Dtos;
using Shouldly;
using Volo.Abp.Application.Dtos;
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
    public async Task GetImportJobErrorsAsync_Should_Return_Empty_When_None_Exist()
    {
        var job = await CreateJobAsync();

        var result = await _appService.GetImportJobErrorsAsync(job.Id, new PagedResultRequestDto { MaxResultCount = 10 });

        result.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetImportJobErrorsAsync_Should_Return_Errors_For_Job()
    {
        var job = await CreateJobAsync();
        await CreateErrorAsync(job.Id, lineNumber: 3);
        await CreateErrorAsync(job.Id, lineNumber: 7);

        var result = await _appService.GetImportJobErrorsAsync(job.Id, new PagedResultRequestDto { MaxResultCount = 10 });

        result.Items.Count.ShouldBe(2);
        result.Items.ShouldContain(e => e.LineNumber == 3);
        result.Items.ShouldContain(e => e.LineNumber == 7);
    }

    [Fact]
    public async Task GetImportJobErrorsAsync_Should_Not_Return_Errors_From_Other_Jobs()
    {
        var job1 = await CreateJobAsync();
        var job2 = await CreateJobAsync();

        await CreateErrorAsync(job2.Id);

        var result = await _appService.GetImportJobErrorsAsync(job1.Id, new PagedResultRequestDto { MaxResultCount = 10 });

        result.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetImportJobAsync_Should_Throw_For_Unknown_Job()
    {
        await Should.ThrowAsync<EntityNotFoundException>(
            () => _appService.GetImportJobAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetImportJobAsync_Should_Return_Processing_Status()
    {
        var jobId = _guidGenerator.Create();
        var job = new ProductImportJob(jobId, "live.csv", "blob", userId: null);
        job.Start();
        await _jobRepository.InsertAsync(job, autoSave: true);

        var result = await _appService.GetImportJobAsync(jobId);

        result.Status.ShouldBe(ProductImportStatus.Processing);
    }

    [Fact]
    public async Task GetImportJobErrorsAsync_Should_Paginate_Errors_By_LineNumber()
    {
        var job = await CreateJobAsync();

        // Insert 5 errors at distinct, predictable line numbers
        foreach (var lineNumber in new[] { 10, 20, 30, 40, 50 })
            await CreateErrorAsync(job.Id, lineNumber);

        // Page 2: skip the first 2 (lines 10, 20) and take 2 → should return lines 30 and 40
        var page2 = await _appService.GetImportJobErrorsAsync(
            job.Id,
            new PagedResultRequestDto { SkipCount = 2, MaxResultCount = 2 });

        page2.Items.Count.ShouldBe(2);
        page2.Items.ShouldContain(e => e.LineNumber == 30);
        page2.Items.ShouldContain(e => e.LineNumber == 40);
        page2.Items.ShouldNotContain(e => e.LineNumber == 10);
        page2.Items.ShouldNotContain(e => e.LineNumber == 20);
        page2.Items.ShouldNotContain(e => e.LineNumber == 50);
    }
}
