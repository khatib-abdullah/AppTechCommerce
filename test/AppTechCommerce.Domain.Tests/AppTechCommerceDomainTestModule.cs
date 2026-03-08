using Volo.Abp.Modularity;

namespace AppTechCommerce;

[DependsOn(
    typeof(AppTechCommerceDomainModule),
    typeof(AppTechCommerceTestBaseModule)
)]
public class AppTechCommerceDomainTestModule : AbpModule
{

}
