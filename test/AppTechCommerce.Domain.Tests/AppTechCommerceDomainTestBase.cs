using Volo.Abp.Modularity;

namespace AppTechCommerce;

/* Inherit from this class for your domain layer tests. */
public abstract class AppTechCommerceDomainTestBase<TStartupModule> : AppTechCommerceTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
