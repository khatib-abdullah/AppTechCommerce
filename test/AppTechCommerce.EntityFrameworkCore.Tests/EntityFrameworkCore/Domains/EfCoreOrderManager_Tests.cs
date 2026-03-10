using AppTechCommerce.Orders;
using Xunit;

namespace AppTechCommerce.EntityFrameworkCore.Domains;

[Collection(AppTechCommerceTestConsts.CollectionDefinitionName)]
public class EfCoreOrderManager_Tests : OrderManager_Tests<AppTechCommerceEntityFrameworkCoreTestModule>
{
}
