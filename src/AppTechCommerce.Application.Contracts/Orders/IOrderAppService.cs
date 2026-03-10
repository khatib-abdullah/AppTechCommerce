using System;
using System.Threading.Tasks;
using AppTechCommerce.Orders.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace AppTechCommerce.Orders;

public interface IOrderAppService : IApplicationService
{
    Task<OrderDto> GetAsync(Guid id);
    Task<PagedResultDto<OrderDto>> GetListAsync(GetOrdersInput input);
    Task<PagedResultDto<OrderDto>> GetMyOrdersAsync(GetOrdersInput input);
    Task<OrderDto> CreateAsync(CreateOrderDto input);
    Task CancelAsync(Guid id);
    Task StartProcessingAsync(Guid id);
    Task CompleteAsync(Guid id);
}
