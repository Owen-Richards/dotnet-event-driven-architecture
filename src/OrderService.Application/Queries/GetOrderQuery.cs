using MediatR;
using OrderService.Application.Common;
using OrderService.Application.DTOs;

namespace OrderService.Application.Queries;

/// <summary>
/// Query to get an order by ID.
/// </summary>
public sealed record GetOrderQuery : IRequest<Result<OrderDto>>
{
    public Guid OrderId { get; init; }
}
