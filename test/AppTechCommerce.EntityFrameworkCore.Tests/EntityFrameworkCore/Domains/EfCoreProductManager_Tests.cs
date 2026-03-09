using AppTechCommerce.Products;
using Xunit;

namespace AppTechCommerce.EntityFrameworkCore.Domains;

[Collection(AppTechCommerceTestConsts.CollectionDefinitionName)]
public class EfCoreProductManager_Tests : ProductManager_Tests<AppTechCommerceEntityFrameworkCoreTestModule>
{
}
