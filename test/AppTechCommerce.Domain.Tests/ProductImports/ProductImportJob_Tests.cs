using System;
using AppTechCommerce.ProductImports;
using Shouldly;
using Xunit;

namespace AppTechCommerce.ProductImports;

public class ProductImportJob_Tests
{
    private static ProductImportJob CreateJob() =>
        new ProductImportJob(Guid.NewGuid(), "products.csv", "blob-abc", "user-1");

    [Fact]
    public void New_Job_Should_Be_Queued()
    {
        var job = CreateJob();
        job.Status.ShouldBe(ProductImportStatus.Queued);
        job.FileName.ShouldBe("products.csv");
        job.BlobName.ShouldBe("blob-abc");
        job.UserId.ShouldBe("user-1");
    }

    [Fact]
    public void Start_Should_Set_Processing()
    {
        var job = CreateJob();
        job.Start();
        job.Status.ShouldBe(ProductImportStatus.Processing);
    }

    [Fact]
    public void Complete_With_Zero_Failures_Should_Set_Completed()
    {
        var job = CreateJob();
        var now = DateTime.UtcNow;
        job.Complete(100, 100, 0, now);

        job.Status.ShouldBe(ProductImportStatus.Completed);
        job.TotalLines.ShouldBe(100);
        job.SuccessCount.ShouldBe(100);
        job.FailureCount.ShouldBe(0);
        job.CompletedAt.ShouldBe(now);
        job.BlobName.ShouldBe(string.Empty);
    }

    [Fact]
    public void Complete_With_Failures_Should_Set_CompletedWithErrors()
    {
        var job = CreateJob();
        job.Complete(100, 90, 10, DateTime.UtcNow);

        job.Status.ShouldBe(ProductImportStatus.CompletedWithErrors);
        job.SuccessCount.ShouldBe(90);
        job.FailureCount.ShouldBe(10);
        job.BlobName.ShouldBe(string.Empty);
    }

    [Fact]
    public void Complete_With_All_Failures_Should_Set_CompletedWithErrors()
    {
        var job = CreateJob();
        job.Complete(5, 0, 5, DateTime.UtcNow);

        job.Status.ShouldBe(ProductImportStatus.CompletedWithErrors);
    }

    [Fact]
    public void MarkFailed_Should_Set_Failed_And_Clear_BlobName()
    {
        var job = CreateJob();
        var now = DateTime.UtcNow;
        job.MarkFailed(now);

        job.Status.ShouldBe(ProductImportStatus.Failed);
        job.CompletedAt.ShouldBe(now);
        job.BlobName.ShouldBe(string.Empty);
    }

    [Fact]
    public void Complete_Should_Clear_BlobName()
    {
        var job = CreateJob();
        job.BlobName.ShouldNotBe(string.Empty);

        job.Complete(10, 10, 0, DateTime.UtcNow);

        job.BlobName.ShouldBe(string.Empty);
    }
}
