using System.Threading.Tasks;
using AppTechCommerce.Hubs;
using Microsoft.AspNetCore.SignalR;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;

namespace AppTechCommerce.ProductImports;

public class ProductImportCompletedEventHandler
    : ILocalEventHandler<ProductImportCompletedEvent>, ITransientDependency
{
    private readonly IHubContext<ProductImportHub> _hubContext;

    public ProductImportCompletedEventHandler(IHubContext<ProductImportHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task HandleEventAsync(ProductImportCompletedEvent eventData)
    {
        var target = eventData.UserId is not null
            ? _hubContext.Clients.User(eventData.UserId)
            : _hubContext.Clients.All;

        await target.SendAsync("ImportCompleted", new
        {
            jobId        = eventData.JobId,
            successCount = eventData.SuccessCount,
            failureCount = eventData.FailureCount
        });
    }
}
