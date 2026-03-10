using Volo.Abp.Settings;

namespace AppTechCommerce.Settings;

public class AppTechCommerceSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(new SettingDefinition(
            AppTechCommerceSettings.ProductImport.MaxFileSizeBytes,
            defaultValue: (1L * 1024 * 1024 * 1024).ToString(), // 1 GB
            isVisibleToClients: false));

        context.Add(new SettingDefinition(
            AppTechCommerceSettings.Autocomplete.MinTermLength,
            defaultValue: "3",
            isVisibleToClients: false));

        context.Add(new SettingDefinition(
            AppTechCommerceSettings.OrderExpiry.CheckIntervalMinutes,
            defaultValue: "5",
            isVisibleToClients: false));

        context.Add(new SettingDefinition(
            AppTechCommerceSettings.OrderExpiry.PendingTimeoutMinutes,
            defaultValue: "30",
            isVisibleToClients: false));
    }
}
