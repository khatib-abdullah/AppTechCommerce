using AppTechCommerce.Samples;
using Xunit;

namespace AppTechCommerce.EntityFrameworkCore.Domains;

[Collection(AppTechCommerceTestConsts.CollectionDefinitionName)]
public class EfCoreSampleDomainTests : SampleDomainTests<AppTechCommerceEntityFrameworkCoreTestModule>
{

}
