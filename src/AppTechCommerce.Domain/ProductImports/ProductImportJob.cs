using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace AppTechCommerce.ProductImports;

public class ProductImportJob : AuditedAggregateRoot<Guid>
{
    public virtual string FileName { get; private set; } = null!;
    public virtual string BlobName { get; private set; } = null!;
    public virtual string? UserId { get; private set; }
    public virtual ProductImportStatus Status { get; private set; }
    public virtual int TotalLines { get; private set; }
    public virtual int SuccessCount { get; private set; }
    public virtual int FailureCount { get; private set; }
    public virtual DateTime? CompletedAt { get; private set; }

    private ProductImportJob() { }

    public ProductImportJob(Guid id, string fileName, string blobName, string? userId) : base(id)
    {
        FileName = fileName;
        BlobName = blobName;
        UserId = userId;
        Status = ProductImportStatus.Queued;
    }

    public void Start() => Status = ProductImportStatus.Processing;

    public void Complete(int totalLines, int successCount, int failureCount, DateTime completedAt)
    {
        TotalLines = totalLines;
        SuccessCount = successCount;
        FailureCount = failureCount;
        Status = failureCount > 0
            ? ProductImportStatus.CompletedWithErrors
            : ProductImportStatus.Completed;
        CompletedAt = completedAt;
        BlobName = string.Empty;
    }

    public void MarkFailed(DateTime completedAt)
    {
        Status = ProductImportStatus.Failed;
        CompletedAt = completedAt;
        BlobName = string.Empty;
    }
}
