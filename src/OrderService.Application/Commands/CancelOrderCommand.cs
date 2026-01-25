using MediatR;
using OrderService.Application.Common;

namespace OrderService.Application.Commands;

/// <summary>
/// Command to cancel an order.
/// </summary>
public sealed record CancelOrderCommand : IRequest<Result>
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = null!;
}
