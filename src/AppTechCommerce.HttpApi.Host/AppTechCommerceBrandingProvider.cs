using Microsoft.Extensions.Localization;
using AppTechCommerce.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Ui.Branding;

namespace AppTechCommerce;

[Dependency(ReplaceServices = true)]
public class AppTechCommerceBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<AppTechCommerceResource> _localizer;

    public AppTechCommerceBrandingProvider(IStringLocalizer<AppTechCommerceResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["AppName"];
}
