using AppTechCommerce.Orders;
using Xunit;

namespace AppTechCommerce.EntityFrameworkCore.Domains;

[Collection(AppTechCommerceTestConsts.CollectionDefinitionName)]
public class EfCoreOrderRepository_Tests : OrderRepository_Tests<AppTechCommerceEntityFrameworkCoreTestModule>
{
}
