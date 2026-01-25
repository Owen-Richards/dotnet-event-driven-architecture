using OrderService.Domain.Common;

namespace OrderService.Domain.Events;

/// <summary>
/// Domain event raised when an order is shipped.
/// </summary>
public sealed record OrderShippedEvent : DomainEventBase
{
    public override string EventType => "OrderShipped";

    public Guid OrderId { get; }
    public string OrderNumber { get; }
    public string TrackingNumber { get; }

    public OrderShippedEvent(Guid orderId, string orderNumber, string trackingNumber)
    {
        OrderId = orderId;
        OrderNumber = orderNumber;
        TrackingNumber = trackingNumber;
    }
}
