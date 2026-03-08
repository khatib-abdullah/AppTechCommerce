using System.Threading.Tasks;

namespace AppTechCommerce.Data;

public interface IAppTechCommerceDbSchemaMigrator
{
    Task MigrateAsync();
}
