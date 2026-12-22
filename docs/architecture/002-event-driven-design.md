# ADR 002: Event-Driven Architecture

## Status

Accepted

## Context

The Order Service needs to communicate with other services in the ecosystem (Inventory, Payment, Notification, etc.) while maintaining loose coupling. We need a strategy for:

- Asynchronous communication between services
- Reliable message delivery
- Event ordering and idempotency
- Scalability and fault tolerance

## Decision

We will implement an event-driven architecture using:

1. **Domain Events**: For in-process notifications within the bounded context
2. **Integration Events**: For cross-service communication via message broker
3. **MassTransit**: As the messaging abstraction layer
4. **RabbitMQ**: As the message broker

### Event Flow

```
┌─────────────┐    Domain Event    ┌─────────────┐
│   Domain    │ ─────────────────> │ Application │
│   Entity    │                    │   Handler   │
└─────────────┘                    └─────────────┘
                                          │
                                          │ Publish
                                          ▼
                                   ┌─────────────┐
                                   │ Integration │
                                   │    Event    │
                                   └─────────────┘
                                          │
                                          │ MassTransit
                                          ▼
┌─────────────┐                    ┌─────────────┐
│   Consumer  │ <───────────────── │  RabbitMQ   │
│  (Service)  │                    │   Broker    │
└─────────────┘                    └─────────────┘
```

### Event Types

**Domain Events** (In-Process)
- `OrderCreatedEvent`
- `OrderConfirmedEvent`
- `OrderShippedEvent`
- `OrderCompletedEvent`
- `OrderCancelledEvent`

**Integration Events** (Cross-Service)
- `OrderCreatedIntegrationEvent`
- `OrderCompletedIntegrationEvent`
- `OrderCancelledIntegrationEvent`

### Event Handling Patterns

1. **Transactional Outbox**: Events are saved in the same database transaction as the order, then delivered to RabbitMQ in the background
2. **Retry Policy**: Failed messages are retried after 1, 5, and 15 seconds
3. **Dead Letter Queue**: Unprocessable messages moved for investigation
4. **Idempotent Consumers**: An inbox table records handled message IDs, so redelivered messages are skipped

## Consequences

### Positive

- **Loose Coupling**: Services don't need to know about each other
- **Scalability**: Independent scaling of producers and consumers
- **Resilience**: System continues operating if consumers are down
- **Auditability**: Message broker provides event history

### Negative

- **Eventual Consistency**: Data may be temporarily inconsistent
- **Complexity**: Distributed systems are harder to debug
- **Delivery Delay and Load**: The outbox adds writes to every request and polls the database
- **Message Ordering**: No guaranteed global ordering
- **Infrastructure Dependency**: Requires message broker availability

### Neutral

- Need to design for idempotency
- Monitoring and observability become critical
- May need saga pattern for distributed transactions

## Implementation Details

### MassTransit Configuration

```csharp
services.AddMassTransit(x =>
{
    x.AddConsumer<OrderCreatedConsumer>();

    x.AddEntityFrameworkOutbox<OrderDbContext>(o =>
    {
        o.UsePostgres();
        o.UseBusOutbox();
    });

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host("rabbitmq", "/", h =>
        {
            h.Username("guest");
            h.Password("guest");
        });

        cfg.UseMessageRetry(r => r.Intervals(
            TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(5),
            TimeSpan.FromSeconds(15)));

        cfg.ConfigureEndpoints(context);
    });
});
```

### Event Publishing

```csharp
public async Task Handle(CreateOrderCommand request, CancellationToken ct)
{
    var order = Order.Create(...);
    order.Submit(); // Raises OrderCreatedEvent

    // Adds the events to the outbox; nothing is sent yet
    await _eventPublisher.PublishManyAsync(order.DomainEvents, ct);

    // Saves the order and its events in one transaction
    await _unitOfWork.SaveChangesAsync(ct);
    order.ClearDomainEvents();
}
```

## References

- [MassTransit Documentation](https://masstransit-project.com/)
- [Event-Driven Architecture Pattern](https://martinfowler.com/articles/201701-event-driven.html)
- [Domain Events vs Integration Events](https://devblogs.microsoft.com/cesardelatorre/domain-events-vs-integration-events-in-domain-driven-design-and-microservices-architectures/)
