using MediatR;
using OrderService.Application.Common;
using OrderService.Application.DTOs;

namespace OrderService.Application.Queries;

/// <summary>
/// Query to get paginated orders.
/// </summary>
public sealed record GetOrdersQuery : IRequest<Result<PagedResult<OrderDto>>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}
