using OrderService.Domain.Common;

namespace OrderService.Domain.Events;

/// <summary>
/// Domain event raised when an order is confirmed.
/// </summary>
public sealed record OrderConfirmedEvent : DomainEventBase
{
    public override string EventType => "OrderConfirmed";

    public Guid OrderId { get; }
    public string OrderNumber { get; }

    public OrderConfirmedEvent(Guid orderId, string orderNumber)
    {
        OrderId = orderId;
        OrderNumber = orderNumber;
    }
}
