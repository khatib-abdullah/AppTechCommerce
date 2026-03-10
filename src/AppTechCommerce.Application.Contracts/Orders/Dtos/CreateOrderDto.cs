using System.Collections.Generic;

namespace AppTechCommerce.Orders.Dtos;

public class CreateOrderDto
{
    public List<CreateOrderItemDto> Items { get; set; } = [];
}
