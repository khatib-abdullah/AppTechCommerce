using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace AppTechCommerce.Data;

/* This is used if database provider does't define
 * IAppTechCommerceDbSchemaMigrator implementation.
 */
public class NullAppTechCommerceDbSchemaMigrator : IAppTechCommerceDbSchemaMigrator, ITransientDependency
{
    public Task MigrateAsync()
    {
        return Task.CompletedTask;
    }
}
