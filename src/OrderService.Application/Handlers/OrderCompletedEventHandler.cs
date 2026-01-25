using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Events;

namespace OrderService.Application.Handlers;

/// <summary>
/// In-process handler for OrderCompletedEvent.
/// Handles side effects within the same transaction boundary.
/// </summary>
public sealed class OrderCompletedEventHandler : INotificationHandler<OrderCompletedEvent>
{
    private readonly ILogger<OrderCompletedEventHandler> _logger;

    public OrderCompletedEventHandler(ILogger<OrderCompletedEventHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(OrderCompletedEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Order completed event received: OrderId={OrderId}, OrderNumber={OrderNumber}, " +
            "CustomerId={CustomerId}",
            notification.OrderId,
            notification.OrderNumber,
            notification.CustomerId);

        // In-process side effects:
        // - Update customer loyalty points
        // - Trigger review request
        // - Update sales metrics
        // - etc.

        return Task.CompletedTask;
    }
}
