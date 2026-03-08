using AppTechCommerce.Localization;
using Volo.Abp.Application.Services;

namespace AppTechCommerce;

/* Inherit your application services from this class.
 */
public abstract class AppTechCommerceAppService : ApplicationService
{
    protected AppTechCommerceAppService()
    {
        LocalizationResource = typeof(AppTechCommerceResource);
    }
}
