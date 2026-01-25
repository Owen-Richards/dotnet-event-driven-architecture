namespace OrderService.Infrastructure.Messaging.IntegrationEvents;

/// <summary>
/// Integration event published when an order is created.
/// Consumed by external services via message broker.
/// </summary>
public sealed record OrderCreatedIntegrationEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredOn { get; init; }
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = null!;
    public Guid CustomerId { get; init; }
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = null!;
    public IReadOnlyList<OrderItemData> Items { get; init; } = Array.Empty<OrderItemData>();

    public sealed record OrderItemData(
        string ProductId,
        string ProductName,
        int Quantity,
        decimal UnitPrice
    );
}
