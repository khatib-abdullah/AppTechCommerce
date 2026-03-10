namespace AppTechCommerce.Settings;

public static class AppTechCommerceSettings
{
    private const string Prefix = "AppTechCommerce";

    public static class ProductImport
    {
        /// <summary>Maximum CSV upload size in bytes. Key: AppTechCommerce.ProductImport.MaxFileSizeBytes</summary>
        public const string MaxFileSizeBytes = Prefix + ".ProductImport.MaxFileSizeBytes";
    }
}
