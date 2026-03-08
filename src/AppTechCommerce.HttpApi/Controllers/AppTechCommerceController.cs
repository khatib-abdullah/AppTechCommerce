using AppTechCommerce.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace AppTechCommerce.Controllers;

/* Inherit your controllers from this class.
 */
public abstract class AppTechCommerceController : AbpControllerBase
{
    protected AppTechCommerceController()
    {
        LocalizationResource = typeof(AppTechCommerceResource);
    }
}
