using MediatR;
using OrderService.Application.Common;
using OrderService.Application.DTOs;

namespace OrderService.Application.Queries;

/// <summary>
/// Query to get orders for a specific customer.
/// </summary>
public sealed record GetCustomerOrdersQuery : IRequest<Result<IReadOnlyList<OrderDto>>>
{
    public Guid CustomerId { get; init; }
}
