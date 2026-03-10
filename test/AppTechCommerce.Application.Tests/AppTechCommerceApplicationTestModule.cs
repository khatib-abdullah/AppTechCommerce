using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Modularity;

namespace AppTechCommerce;

[DependsOn(
    typeof(AppTechCommerceApplicationModule),
    typeof(AppTechCommerceDomainTestModule)
)]
public class AppTechCommerceApplicationTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Replace the Medallion.Threading-backed lock with a local SemaphoreSlim
        // implementation so tests don't require an external IDistributedLockProvider.
        context.Services.Replace(
            ServiceDescriptor.Singleton<IAbpDistributedLock, LocalAbpDistributedLock>());
    }
}
