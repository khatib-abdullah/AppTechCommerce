using System;
using Volo.Abp.Domain.Entities;

namespace AppTechCommerce.ProductImports;

public class ProductImportError : AggregateRoot<Guid>
{
    public virtual Guid JobId { get; private set; }
    public virtual int LineNumber { get; private set; }
    public virtual string RawLine { get; private set; } = null!;
    public virtual string ErrorMessage { get; private set; } = null!;

    private ProductImportError() { }

    public ProductImportError(Guid id, Guid jobId, int lineNumber, string rawLine, string errorMessage)
        : base(id)
    {
        JobId = jobId;
        LineNumber = lineNumber;
        RawLine = rawLine ?? string.Empty;
        ErrorMessage = errorMessage;
    }
}
