using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using AppTechCommerce.Data;
using Volo.Abp.DependencyInjection;

namespace AppTechCommerce.EntityFrameworkCore;

public class EntityFrameworkCoreAppTechCommerceDbSchemaMigrator
    : IAppTechCommerceDbSchemaMigrator, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;

    public EntityFrameworkCoreAppTechCommerceDbSchemaMigrator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task MigrateAsync()
    {
        /* We intentionally resolving the AppTechCommerceDbContext
         * from IServiceProvider (instead of directly injecting it)
         * to properly get the connection string of the current tenant in the
         * current scope.
         */

        await _serviceProvider
            .GetRequiredService<AppTechCommerceDbContext>()
            .Database
            .MigrateAsync();
    }
}
