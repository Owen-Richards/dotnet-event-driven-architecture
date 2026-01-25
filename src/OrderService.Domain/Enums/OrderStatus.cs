namespace OrderService.Domain.Enums;

/// <summary>
/// Represents the lifecycle states of an order.
/// </summary>
public enum OrderStatus
{
    /// <summary>Order has been created but not yet submitted</summary>
    Draft = 0,

    /// <summary>Order has been submitted and is pending processing</summary>
    Pending = 1,

    /// <summary>Order has been confirmed and payment accepted</summary>
    Confirmed = 2,

    /// <summary>Order is being prepared for shipment</summary>
    Processing = 3,

    /// <summary>Order has been shipped</summary>
    Shipped = 4,

    /// <summary>Order has been delivered to the customer</summary>
    Delivered = 5,

    /// <summary>Order has been completed successfully</summary>
    Completed = 6,

    /// <summary>Order has been cancelled</summary>
    Cancelled = 7,

    /// <summary>Order has been refunded</summary>
    Refunded = 8
}
