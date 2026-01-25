using OrderService.Domain.Common;

namespace OrderService.Domain.Events;

/// <summary>
/// Domain event raised when an order is completed.
/// </summary>
public sealed record OrderCompletedEvent : DomainEventBase
{
    public override string EventType => "OrderCompleted";

    public Guid OrderId { get; }
    public string OrderNumber { get; }
    public Guid CustomerId { get; }

    public OrderCompletedEvent(Guid orderId, string orderNumber, Guid customerId)
    {
        OrderId = orderId;
        OrderNumber = orderNumber;
        CustomerId = customerId;
    }
}
