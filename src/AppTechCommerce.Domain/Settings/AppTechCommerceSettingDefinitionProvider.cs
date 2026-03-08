using Volo.Abp.Settings;

namespace AppTechCommerce.Settings;

public class AppTechCommerceSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        //Define your own settings here. Example:
        //context.Add(new SettingDefinition(AppTechCommerceSettings.MySetting1));
    }
}
