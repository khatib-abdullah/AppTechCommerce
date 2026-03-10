using System;
using AppTechCommerce.ProductImports;

namespace AppTechCommerce.Products.Dtos;

public class ProductImportJobStatusDto
{
    public Guid JobId { get; set; }
    public string FileName { get; set; } = null!;
    public ProductImportStatus Status { get; set; }
    public int TotalLines { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class ImportJobErrorDto
{
    public Guid JobId { get; set; }
    public int LineNumber { get; set; }
    public string RawLine { get; set; } = null!;
    public string ErrorMessage { get; set; } = null!;
}
