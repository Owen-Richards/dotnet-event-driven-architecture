using MediatR;
using OrderService.Application.Common;
using OrderService.Application.DTOs;

namespace OrderService.Application.Commands;

/// <summary>
/// Command to update an existing order.
/// </summary>
public sealed record UpdateOrderCommand : IRequest<Result<OrderDto>>
{
    public Guid OrderId { get; init; }
    public AddressDto? ShippingAddress { get; init; }
    public string? Notes { get; init; }
}
