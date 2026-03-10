using AppTechCommerce.Orders;
using Xunit;

namespace AppTechCommerce.EntityFrameworkCore.Applications;

[Collection(AppTechCommerceTestConsts.CollectionDefinitionName)]
public class EfCoreOrderAppService_Tests : OrderAppService_Tests<AppTechCommerceEntityFrameworkCoreTestModule>
{
}
