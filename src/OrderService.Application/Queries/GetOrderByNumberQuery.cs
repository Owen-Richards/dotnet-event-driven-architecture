using MediatR;
using OrderService.Application.Common;
using OrderService.Application.DTOs;

namespace OrderService.Application.Queries;

/// <summary>
/// Query to get an order by order number.
/// </summary>
public sealed record GetOrderByNumberQuery : IRequest<Result<OrderDto>>
{
    public string OrderNumber { get; init; } = null!;
}
