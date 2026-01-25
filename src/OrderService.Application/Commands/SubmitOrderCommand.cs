using MediatR;
using OrderService.Application.Common;
using OrderService.Application.DTOs;

namespace OrderService.Application.Commands;

/// <summary>
/// Command to submit a draft order.
/// </summary>
public sealed record SubmitOrderCommand : IRequest<Result<OrderDto>>
{
    public Guid OrderId { get; init; }
}
