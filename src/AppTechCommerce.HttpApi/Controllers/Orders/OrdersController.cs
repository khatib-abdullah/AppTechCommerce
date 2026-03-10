using System;
using System.Threading.Tasks;
using AppTechCommerce.Orders;
using AppTechCommerce.Orders.Dtos;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;

namespace AppTechCommerce.Controllers.Orders;

[Area("app")]
[Route("api/app/orders")]
public class OrdersController : AppTechCommerceController, IOrderAppService
{
    private readonly IOrderAppService _orderAppService;

    public OrdersController(IOrderAppService orderAppService)
    {
        _orderAppService = orderAppService;
    }

    [HttpGet("{id}")]
    public virtual Task<OrderDto> GetAsync(Guid id)
        => _orderAppService.GetAsync(id);

    [HttpGet]
    public virtual Task<PagedResultDto<OrderDto>> GetListAsync([FromQuery] GetOrdersInput input)
        => _orderAppService.GetListAsync(input);

    [HttpGet("my")]
    public virtual Task<PagedResultDto<OrderDto>> GetMyOrdersAsync([FromQuery] GetOrdersInput input)
        => _orderAppService.GetMyOrdersAsync(input);

    [HttpPost]
    public virtual Task<OrderDto> CreateAsync([FromBody] CreateOrderDto input)
        => _orderAppService.CreateAsync(input);

    [HttpPost("{id}/cancel")]
    public virtual Task CancelAsync(Guid id)
        => _orderAppService.CancelAsync(id);

    [HttpPost("{id}/start-processing")]
    public virtual Task StartProcessingAsync(Guid id)
        => _orderAppService.StartProcessingAsync(id);

    [HttpPost("{id}/complete")]
    public virtual Task CompleteAsync(Guid id)
        => _orderAppService.CompleteAsync(id);
}
