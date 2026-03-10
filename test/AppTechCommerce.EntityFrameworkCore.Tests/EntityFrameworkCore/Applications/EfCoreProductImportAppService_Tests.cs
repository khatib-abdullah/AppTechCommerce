using AppTechCommerce.ProductImports;
using Xunit;

namespace AppTechCommerce.EntityFrameworkCore.Applications;

[Collection(AppTechCommerceTestConsts.CollectionDefinitionName)]
public class EfCoreProductImportAppService_Tests : ProductImportAppService_Tests<AppTechCommerceEntityFrameworkCoreTestModule>
{
}
