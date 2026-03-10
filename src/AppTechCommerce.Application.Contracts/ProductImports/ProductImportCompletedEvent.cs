using System;

namespace AppTechCommerce.ProductImports;

public class ProductImportCompletedEvent
{
    public Guid JobId { get; set; }
    public string? UserId { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
}
