using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Domain.Events;

namespace OrderService.Application.Handlers;

/// <summary>
/// In-process handler for OrderCreatedEvent.
/// Handles side effects within the same transaction boundary.
/// </summary>
public sealed class OrderCreatedEventHandler : INotificationHandler<OrderCreatedEvent>
{
    private readonly ILogger<OrderCreatedEventHandler> _logger;

    public OrderCreatedEventHandler(ILogger<OrderCreatedEventHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(OrderCreatedEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Order created event received: OrderId={OrderId}, OrderNumber={OrderNumber}, " +
            "CustomerId={CustomerId}, TotalAmount={TotalAmount} {Currency}, Items={ItemCount}",
            notification.OrderId,
            notification.OrderNumber,
            notification.CustomerId,
            notification.TotalAmount,
            notification.Currency,
            notification.Items.Count);

        // In-process side effects:
        // - Update analytics
        // - Send internal notifications
        // - Trigger inventory reservations
        // - etc.

        return Task.CompletedTask;
    }
}
