using MassTransit;
using Microsoft.Extensions.Logging;
using OrderService.Infrastructure.Messaging.IntegrationEvents;

namespace OrderService.Infrastructure.Messaging.Consumers;

/// <summary>
/// Consumer for OrderCompletedIntegrationEvent.
/// Demonstrates consuming events from the message broker.
/// </summary>
public sealed class OrderCompletedConsumer : IConsumer<OrderCompletedIntegrationEvent>
{
    private readonly ILogger<OrderCompletedConsumer> _logger;

    public OrderCompletedConsumer(ILogger<OrderCompletedConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<OrderCompletedIntegrationEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Consumed OrderCompletedIntegrationEvent: OrderId={OrderId}, OrderNumber={OrderNumber}, " +
            "CustomerId={CustomerId}",
            message.OrderId,
            message.OrderNumber,
            message.CustomerId);

        // Here you would typically:
        // - Send order completion email
        // - Update customer loyalty points
        // - Trigger review request
        // - Update analytics/reporting
        // etc.

        return Task.CompletedTask;
    }
}
