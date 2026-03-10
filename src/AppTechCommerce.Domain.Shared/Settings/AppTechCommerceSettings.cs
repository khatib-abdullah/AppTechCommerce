namespace AppTechCommerce.Settings;

public static class AppTechCommerceSettings
{
    private const string Prefix = "AppTechCommerce";

    public static class ProductImport
    {
        /// <summary>Maximum CSV upload size in bytes. Key: AppTechCommerce.ProductImport.MaxFileSizeBytes</summary>
        public const string MaxFileSizeBytes = Prefix + ".ProductImport.MaxFileSizeBytes";
    }

    public static class Autocomplete
    {
        /// <summary>Minimum characters required to trigger autocomplete search. Key: AppTechCommerce.Autocomplete.MinTermLength</summary>
        public const string MinTermLength = Prefix + ".Autocomplete.MinTermLength";
    }

    public static class OrderExpiry
    {
        /// <summary>How often to sweep for expired pending orders (minutes). Key: AppTechCommerce.OrderExpiry.CheckIntervalMinutes</summary>
        public const string CheckIntervalMinutes = Prefix + ".OrderExpiry.CheckIntervalMinutes";

        /// <summary>Minutes a Pending order may remain before being expired. Key: AppTechCommerce.OrderExpiry.PendingTimeoutMinutes</summary>
        public const string PendingTimeoutMinutes = Prefix + ".OrderExpiry.PendingTimeoutMinutes";
    }
}
