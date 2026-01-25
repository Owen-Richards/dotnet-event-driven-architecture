using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Common;
using OrderService.Application.DTOs;
using OrderService.Application.Mappings;
using OrderService.Application.Queries;
using OrderService.Domain.Interfaces;

namespace OrderService.Application.Handlers;

/// <summary>
/// Handler for GetOrderQuery.
/// </summary>
public sealed class GetOrderQueryHandler : IRequestHandler<GetOrderQuery, Result<OrderDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;
    private readonly ILogger<GetOrderQueryHandler> _logger;
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(5);

    public GetOrderQueryHandler(
        IUnitOfWork unitOfWork,
        ICacheService cacheService,
        ILogger<GetOrderQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<Result<OrderDto>> Handle(
        GetOrderQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            var cacheKey = $"orders:{request.OrderId}";

            // Try cache first
            var cachedOrder = await _cacheService.GetAsync<OrderDto>(cacheKey, cancellationToken);
            if (cachedOrder is not null)
            {
                _logger.LogDebug("Order {OrderId} retrieved from cache", request.OrderId);
                return Result.Success(cachedOrder);
            }

            // Get from database
            var order = await _unitOfWork.Orders.GetByIdAsync(request.OrderId, cancellationToken);

            if (order is null)
            {
                _logger.LogWarning("Order {OrderId} not found", request.OrderId);
                return Result.Failure<OrderDto>($"Order with ID '{request.OrderId}' not found", "NOT_FOUND");
            }

            var orderDto = order.ToDto();

            // Cache the result
            await _cacheService.SetAsync(cacheKey, orderDto, CacheExpiration, cancellationToken);

            _logger.LogDebug("Order {OrderId} retrieved from database and cached", request.OrderId);

            return Result.Success(orderDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order {OrderId}", request.OrderId);
            return Result.Failure<OrderDto>("An error occurred while retrieving the order", "INTERNAL_ERROR");
        }
    }
}
