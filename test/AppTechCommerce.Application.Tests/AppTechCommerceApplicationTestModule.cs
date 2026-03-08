using Volo.Abp.Modularity;

namespace AppTechCommerce;

[DependsOn(
    typeof(AppTechCommerceApplicationModule),
    typeof(AppTechCommerceDomainTestModule)
)]
public class AppTechCommerceApplicationTestModule : AbpModule
{

}
