using System.ComponentModel.DataAnnotations;

namespace AppTechCommerce.ProductImports;

public class ImportFromGoogleDriveInput
{
    /// <summary>
    /// A Google Drive file ID or any of its share URL formats:
    /// https://drive.google.com/file/d/{fileId}/view
    /// https://drive.google.com/open?id={fileId}
    /// </summary>
    [Required]
    public string FileIdOrUrl { get; set; } = null!;
}
