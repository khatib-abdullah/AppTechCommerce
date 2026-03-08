using AppTechCommerce.EntityFrameworkCore;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace AppTechCommerce.DbMigrator;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AppTechCommerceEntityFrameworkCoreModule),
    typeof(AppTechCommerceApplicationContractsModule)
)]
public class AppTechCommerceDbMigratorModule : AbpModule
{
}
