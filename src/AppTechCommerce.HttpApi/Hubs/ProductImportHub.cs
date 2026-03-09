using Volo.Abp.AspNetCore.SignalR;

namespace AppTechCommerce.Hubs;

public class ProductImportHub : AbpHub
{
    // Server-push only — no client-invokable methods.
    // AbpHub provides CurrentUser, Logger, etc.
    // Default route: /signalr-hubs/product-import
}
