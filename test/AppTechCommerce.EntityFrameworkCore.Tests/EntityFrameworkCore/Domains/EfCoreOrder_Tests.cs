using AppTechCommerce.Orders;
using Xunit;

namespace AppTechCommerce.EntityFrameworkCore.Domains;

[Collection(AppTechCommerceTestConsts.CollectionDefinitionName)]
public class EfCoreOrder_Tests : Order_Tests<AppTechCommerceEntityFrameworkCoreTestModule>
{
}
