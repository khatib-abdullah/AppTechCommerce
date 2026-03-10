namespace AppTechCommerce;

public static class AppTechCommerceDomainErrorCodes
{
    public const string ProductSkuAlreadyExists   = "AppTechCommerce:Products:00001";
    public const string ProductNameRequired        = "AppTechCommerce:Products:00002";
    public const string ProductNameTooLong         = "AppTechCommerce:Products:00003";
    public const string ProductSkuRequired         = "AppTechCommerce:Products:00004";
    public const string ProductSkuTooLong          = "AppTechCommerce:Products:00005";
    public const string ProductPriceTooLow         = "AppTechCommerce:Products:00006";
    public const string ProductStockNegative       = "AppTechCommerce:Products:00007";
    public const string ProductDescriptionTooLong  = "AppTechCommerce:Products:00008";

    public const string ProductImportEmptyFile            = "AppTechCommerce:ProductImport:00001";
    public const string ProductImportFileTooLarge         = "AppTechCommerce:ProductImport:00002";
    public const string GoogleDriveDownloadFailed         = "AppTechCommerce:ProductImport:00003";
    public const string GoogleDriveFileNotPublic          = "AppTechCommerce:ProductImport:00004";

    public const string OrderInsufficientStock          = "AppTechCommerce:Orders:00001";
    public const string OrderCannotBeCancelled          = "AppTechCommerce:Orders:00002";
    public const string OrderAlreadyCancelled           = "AppTechCommerce:Orders:00003";
    public const string OrderInvalidStatusTransition    = "AppTechCommerce:Orders:00004";
    public const string OrderNoItems                    = "AppTechCommerce:Orders:00005";
}
