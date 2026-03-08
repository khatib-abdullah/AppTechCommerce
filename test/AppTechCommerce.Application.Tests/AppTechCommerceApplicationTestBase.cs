using Volo.Abp.Modularity;

namespace AppTechCommerce;

public abstract class AppTechCommerceApplicationTestBase<TStartupModule> : AppTechCommerceTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
