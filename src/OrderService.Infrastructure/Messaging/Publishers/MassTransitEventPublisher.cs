using MassTransit;
using Microsoft.Extensions.Logging;
using OrderService.Application.Common;
using OrderService.Domain.Common;
using OrderService.Domain.Events;
using OrderService.Infrastructure.Messaging.IntegrationEvents;

namespace OrderService.Infrastructure.Messaging.Publishers;

/// <summary>
/// MassTransit-based event publisher implementation.
/// Publishes domain events to RabbitMQ as integration events.
/// </summary>
public sealed class MassTransitEventPublisher : IEventPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<MassTransitEventPublisher> _logger;

    public MassTransitEventPublisher(
        IPublishEndpoint publishEndpoint,
        ILogger<MassTransitEventPublisher> logger)
    {
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IDomainEvent
    {
        var integrationEvent = MapToIntegrationEvent(@event);

        if (integrationEvent is null)
        {
            _logger.LogDebug(
                "No integration event mapping found for domain event {EventType}",
                @event.EventType);
            return;
        }

        await _publishEndpoint.Publish(integrationEvent, cancellationToken);

        _logger.LogInformation(
            "Published integration event {EventType} with ID {EventId}",
            @event.EventType, @event.EventId);
    }

    public async Task PublishManyAsync(
        IEnumerable<IDomainEvent> events,
        CancellationToken cancellationToken = default)
    {
        foreach (var @event in events)
        {
            await PublishAsync(@event, cancellationToken);
        }
    }

    private static object? MapToIntegrationEvent(IDomainEvent domainEvent)
    {
        return domainEvent switch
        {
            OrderCreatedEvent e => new OrderCreatedIntegrationEvent
            {
                EventId = e.EventId,
                OccurredOn = e.OccurredOn,
                OrderId = e.OrderId,
                OrderNumber = e.OrderNumber,
                CustomerId = e.CustomerId,
                TotalAmount = e.TotalAmount,
                Currency = e.Currency,
                Items = e.Items.Select(i => new OrderCreatedIntegrationEvent.OrderItemData(
                    i.ProductId,
                    i.ProductName,
                    i.Quantity,
                    i.UnitPrice
                )).ToList()
            },

            OrderCompletedEvent e => new OrderCompletedIntegrationEvent
            {
                EventId = e.EventId,
                OccurredOn = e.OccurredOn,
                OrderId = e.OrderId,
                OrderNumber = e.OrderNumber,
                CustomerId = e.CustomerId
            },

            OrderCancelledEvent e => new OrderCancelledIntegrationEvent
            {
                EventId = e.EventId,
                OccurredOn = e.OccurredOn,
                OrderId = e.OrderId,
                OrderNumber = e.OrderNumber,
                Reason = e.Reason
            },

            _ => null
        };
    }
}
