using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Commands;
using OrderService.Application.Common;
using OrderService.Domain.Exceptions;
using OrderService.Domain.Interfaces;

namespace OrderService.Application.Handlers;

/// <summary>
/// Handler for CancelOrderCommand.
/// </summary>
public sealed class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublisher _eventPublisher;
    private readonly ICacheService _cacheService;
    private readonly ILogger<CancelOrderCommandHandler> _logger;

    public CancelOrderCommandHandler(
        IUnitOfWork unitOfWork,
        IEventPublisher eventPublisher,
        ICacheService cacheService,
        ILogger<CancelOrderCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _eventPublisher = eventPublisher;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<Result> Handle(
        CancelOrderCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(request.OrderId, cancellationToken);

            if (order is null)
            {
                return Result.Failure($"Order with ID '{request.OrderId}' not found", "NOT_FOUND");
            }

            order.Cancel(request.Reason);

            _unitOfWork.Orders.Update(order);
            // Publish before saving: the outbox stores events in the same transaction as the order.
            await _eventPublisher.PublishManyAsync(order.DomainEvents, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            order.ClearDomainEvents();

            // Invalidate cache
            await _cacheService.RemoveAsync($"orders:{request.OrderId}", cancellationToken);
            await _cacheService.RemoveByPatternAsync($"orders:customer:{order.CustomerId}:*", cancellationToken);

            _logger.LogInformation(
                "Order {OrderNumber} cancelled. Reason: {Reason}",
                order.OrderNumber, request.Reason);

            return Result.Success();
        }
        catch (DomainException ex)
        {
            _logger.LogWarning(ex, "Domain error cancelling order: {Message}", ex.Message);
            return Result.Failure(ex.Message, ex.Code);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling order {OrderId}", request.OrderId);
            return Result.Failure("An error occurred while cancelling the order", "INTERNAL_ERROR");
        }
    }
}
