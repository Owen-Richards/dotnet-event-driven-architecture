using MassTransit;
using Microsoft.Extensions.Logging;
using OrderService.Infrastructure.Messaging.IntegrationEvents;

namespace OrderService.Infrastructure.Messaging.Consumers;

/// <summary>
/// Consumer for OrderCreatedIntegrationEvent.
/// Demonstrates consuming events from the message broker.
/// </summary>
public sealed class OrderCreatedConsumer : IConsumer<OrderCreatedIntegrationEvent>
{
    private readonly ILogger<OrderCreatedConsumer> _logger;

    public OrderCreatedConsumer(ILogger<OrderCreatedConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<OrderCreatedIntegrationEvent> context)
    {
        var message = context.Message;

        _logger.LogInformation(
            "Consumed OrderCreatedIntegrationEvent: OrderId={OrderId}, OrderNumber={OrderNumber}, " +
            "CustomerId={CustomerId}, TotalAmount={TotalAmount} {Currency}",
            message.OrderId,
            message.OrderNumber,
            message.CustomerId,
            message.TotalAmount,
            message.Currency);

        // Here you would typically:
        // - Send notification emails
        // - Update external systems
        // - Trigger inventory reservation
        // - Process payment
        // etc.

        return Task.CompletedTask;
    }
}
