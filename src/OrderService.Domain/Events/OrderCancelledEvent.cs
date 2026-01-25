using OrderService.Domain.Common;

namespace OrderService.Domain.Events;

/// <summary>
/// Domain event raised when an order is cancelled.
/// </summary>
public sealed record OrderCancelledEvent : DomainEventBase
{
    public override string EventType => "OrderCancelled";

    public Guid OrderId { get; }
    public string OrderNumber { get; }
    public string Reason { get; }

    public OrderCancelledEvent(Guid orderId, string orderNumber, string reason)
    {
        OrderId = orderId;
        OrderNumber = orderNumber;
        Reason = reason;
    }
}
