using System;

namespace AppTechCommerce.Products.Dtos;

public class ProductImportCsvResultDto
{
    public Guid JobId { get; set; }
    public string Message { get; set; } = "Import started. You will be notified when complete.";
}
