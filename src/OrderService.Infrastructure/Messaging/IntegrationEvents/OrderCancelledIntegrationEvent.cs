namespace OrderService.Infrastructure.Messaging.IntegrationEvents;

/// <summary>
/// Integration event published when an order is cancelled.
/// Consumed by external services via message broker.
/// </summary>
public sealed record OrderCancelledIntegrationEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredOn { get; init; }
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = null!;
    public string Reason { get; init; } = null!;
}
