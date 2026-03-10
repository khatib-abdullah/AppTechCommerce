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
    }
}
