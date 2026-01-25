using OrderService.Domain.Enums;

namespace OrderService.Application.DTOs;

/// <summary>
/// Data transfer object for Order.
/// </summary>
public sealed record OrderDto
{
    public Guid Id { get; init; }
    public string OrderNumber { get; init; } = null!;
    public Guid CustomerId { get; init; }
    public OrderStatus Status { get; init; }
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = null!;
    public AddressDto ShippingAddress { get; init; } = null!;
    public AddressDto? BillingAddress { get; init; }
    public string? Notes { get; init; }
    public IReadOnlyList<OrderItemDto> Items { get; init; } = Array.Empty<OrderItemDto>();
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public int Version { get; init; }
}

/// <summary>
/// Data transfer object for OrderItem.
/// </summary>
public sealed record OrderItemDto
{
    public Guid Id { get; init; }
    public string ProductId { get; init; } = null!;
    public string ProductName { get; init; } = null!;
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
    public decimal TotalPrice { get; init; }
}

/// <summary>
/// Data transfer object for Address.
/// </summary>
public sealed record AddressDto
{
    public string Street { get; init; } = null!;
    public string City { get; init; } = null!;
    public string State { get; init; } = null!;
    public string Country { get; init; } = null!;
    public string ZipCode { get; init; } = null!;
}
