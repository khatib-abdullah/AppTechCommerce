using AppTechCommerce.ProductImports;
using Xunit;

namespace AppTechCommerce.EntityFrameworkCore.Applications;

[Collection(AppTechCommerceTestConsts.CollectionDefinitionName)]
public class EfCoreProductImportProcessor_Tests : ProductImportProcessor_Tests<AppTechCommerceEntityFrameworkCoreTestModule>
{
}
