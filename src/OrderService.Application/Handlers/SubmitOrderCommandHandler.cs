using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Commands;
using OrderService.Application.Common;
using OrderService.Application.DTOs;
using OrderService.Application.Mappings;
using OrderService.Domain.Exceptions;
using OrderService.Domain.Interfaces;

namespace OrderService.Application.Handlers;

/// <summary>
/// Handler for SubmitOrderCommand.
/// </summary>
public sealed class SubmitOrderCommandHandler : IRequestHandler<SubmitOrderCommand, Result<OrderDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublisher _eventPublisher;
    private readonly ICacheService _cacheService;
    private readonly ILogger<SubmitOrderCommandHandler> _logger;

    public SubmitOrderCommandHandler(
        IUnitOfWork unitOfWork,
        IEventPublisher eventPublisher,
        ICacheService cacheService,
        ILogger<SubmitOrderCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _eventPublisher = eventPublisher;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<Result<OrderDto>> Handle(
        SubmitOrderCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(request.OrderId, cancellationToken);

            if (order is null)
            {
                return Result.Failure<OrderDto>($"Order with ID '{request.OrderId}' not found", "NOT_FOUND");
            }

            order.Submit();

            _unitOfWork.Orders.Update(order);
            // Publish before saving: the outbox stores events in the same transaction as the order.
            await _eventPublisher.PublishManyAsync(order.DomainEvents, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            order.ClearDomainEvents();

            // Invalidate cache
            await _cacheService.RemoveAsync($"orders:{request.OrderId}", cancellationToken);
            await _cacheService.RemoveByPatternAsync($"orders:customer:{order.CustomerId}:*", cancellationToken);

            _logger.LogInformation("Order {OrderNumber} submitted", order.OrderNumber);

            return Result.Success(order.ToDto());
        }
        catch (DomainException ex)
        {
            _logger.LogWarning(ex, "Domain error submitting order: {Message}", ex.Message);
            return Result.Failure<OrderDto>(ex.Message, ex.Code);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting order {OrderId}", request.OrderId);
            return Result.Failure<OrderDto>("An error occurred while submitting the order", "INTERNAL_ERROR");
        }
    }
}
