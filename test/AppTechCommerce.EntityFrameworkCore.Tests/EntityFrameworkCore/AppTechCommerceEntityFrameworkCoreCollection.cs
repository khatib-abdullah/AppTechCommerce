using Xunit;

namespace AppTechCommerce.EntityFrameworkCore;

[CollectionDefinition(AppTechCommerceTestConsts.CollectionDefinitionName)]
public class AppTechCommerceEntityFrameworkCoreCollection : ICollectionFixture<AppTechCommerceEntityFrameworkCoreFixture>
{

}
