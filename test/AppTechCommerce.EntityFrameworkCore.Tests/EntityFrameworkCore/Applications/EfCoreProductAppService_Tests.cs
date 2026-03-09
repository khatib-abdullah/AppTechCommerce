using AppTechCommerce.Products;
using Xunit;

namespace AppTechCommerce.EntityFrameworkCore.Applications;

[Collection(AppTechCommerceTestConsts.CollectionDefinitionName)]
public class EfCoreProductAppService_Tests : ProductAppService_Tests<AppTechCommerceEntityFrameworkCoreTestModule>
{
}
