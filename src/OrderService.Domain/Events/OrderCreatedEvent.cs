using OrderService.Domain.Common;

namespace OrderService.Domain.Events;

/// <summary>
/// Domain event raised when an order is submitted.
/// </summary>
public sealed record OrderCreatedEvent : DomainEventBase
{
    public override string EventType => "OrderCreated";

    public Guid OrderId { get; }
    public string OrderNumber { get; }
    public Guid CustomerId { get; }
    public decimal TotalAmount { get; }
    public string Currency { get; }
    public IReadOnlyList<OrderItemData> Items { get; }

    public OrderCreatedEvent(
        Guid orderId,
        string orderNumber,
        Guid customerId,
        decimal totalAmount,
        string currency,
        IReadOnlyList<OrderItemData> items)
    {
        OrderId = orderId;
        OrderNumber = orderNumber;
        CustomerId = customerId;
        TotalAmount = totalAmount;
        Currency = currency;
        Items = items;
    }

    public sealed record OrderItemData(
        string ProductId,
        string ProductName,
        int Quantity,
        decimal UnitPrice
    );
}
