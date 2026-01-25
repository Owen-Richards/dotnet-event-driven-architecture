using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Common;
using OrderService.Application.DTOs;
using OrderService.Application.Mappings;
using OrderService.Application.Queries;
using OrderService.Domain.Interfaces;

namespace OrderService.Application.Handlers;

/// <summary>
/// Handler for GetCustomerOrdersQuery.
/// </summary>
public sealed class GetCustomerOrdersQueryHandler
    : IRequestHandler<GetCustomerOrdersQuery, Result<IReadOnlyList<OrderDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;
    private readonly ILogger<GetCustomerOrdersQueryHandler> _logger;
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(5);

    public GetCustomerOrdersQueryHandler(
        IUnitOfWork unitOfWork,
        ICacheService cacheService,
        ILogger<GetCustomerOrdersQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<OrderDto>>> Handle(
        GetCustomerOrdersQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            var cacheKey = $"orders:customer:{request.CustomerId}:all";

            // Try cache first
            var cachedOrders = await _cacheService.GetAsync<List<OrderDto>>(cacheKey, cancellationToken);
            if (cachedOrders is not null)
            {
                _logger.LogDebug(
                    "Customer {CustomerId} orders retrieved from cache",
                    request.CustomerId);
                return Result.Success<IReadOnlyList<OrderDto>>(cachedOrders);
            }

            // Get from database
            var orders = await _unitOfWork.Orders.GetByCustomerIdAsync(
                request.CustomerId, cancellationToken);

            var orderDtos = orders.Select(o => o.ToDto()).ToList();

            // Cache the result
            await _cacheService.SetAsync(cacheKey, orderDtos, CacheExpiration, cancellationToken);

            _logger.LogDebug(
                "Retrieved {Count} orders for customer {CustomerId}",
                orderDtos.Count, request.CustomerId);

            return Result.Success<IReadOnlyList<OrderDto>>(orderDtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error retrieving orders for customer {CustomerId}",
                request.CustomerId);
            return Result.Failure<IReadOnlyList<OrderDto>>(
                "An error occurred while retrieving customer orders", "INTERNAL_ERROR");
        }
    }
}
