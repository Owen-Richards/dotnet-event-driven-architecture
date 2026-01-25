using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Common;
using OrderService.Application.DTOs;
using OrderService.Application.Mappings;
using OrderService.Application.Queries;
using OrderService.Domain.Interfaces;

namespace OrderService.Application.Handlers;

/// <summary>
/// Handler for GetOrdersQuery.
/// </summary>
public sealed class GetOrdersQueryHandler : IRequestHandler<GetOrdersQuery, Result<PagedResult<OrderDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<GetOrdersQueryHandler> _logger;

    public GetOrdersQueryHandler(
        IUnitOfWork unitOfWork,
        ILogger<GetOrdersQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<PagedResult<OrderDto>>> Handle(
        GetOrdersQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            var orders = await _unitOfWork.Orders.GetAllAsync(
                request.PageNumber,
                request.PageSize,
                cancellationToken);

            var totalCount = await _unitOfWork.Orders.GetTotalCountAsync(cancellationToken);

            var orderDtos = orders.Select(o => o.ToDto()).ToList();

            var result = PagedResult<OrderDto>.Create(
                orderDtos,
                request.PageNumber,
                request.PageSize,
                totalCount);

            _logger.LogDebug(
                "Retrieved {Count} orders (page {Page}/{TotalPages})",
                orderDtos.Count, request.PageNumber, result.TotalPages);

            return Result.Success(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving orders");
            return Result.Failure<PagedResult<OrderDto>>(
                "An error occurred while retrieving orders", "INTERNAL_ERROR");
        }
    }
}
