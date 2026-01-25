using MediatR;
using OrderService.Application.Common;
using OrderService.Application.DTOs;

namespace OrderService.Application.Commands;

/// <summary>
/// Command to create a new order.
/// </summary>
public sealed record CreateOrderCommand : IRequest<Result<OrderDto>>
{
    public Guid CustomerId { get; init; }
    public AddressDto ShippingAddress { get; init; } = null!;
    public AddressDto? BillingAddress { get; init; }
    public string? Notes { get; init; }
    public IReadOnlyList<CreateOrderItemCommand> Items { get; init; } = Array.Empty<CreateOrderItemCommand>();
}

/// <summary>
/// Command to add an item when creating an order.
/// </summary>
public sealed record CreateOrderItemCommand
{
    public string ProductId { get; init; } = null!;
    public string ProductName { get; init; } = null!;
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
}
