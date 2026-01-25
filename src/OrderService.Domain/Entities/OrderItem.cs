using OrderService.Domain.Common;
using OrderService.Domain.Exceptions;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Entities;

/// <summary>
/// Represents a single line item within an order.
/// Belongs to the Order aggregate and cannot exist independently.
/// </summary>
public sealed class OrderItem : Entity<Guid>
{
    public Guid OrderId { get; private set; }
    public string ProductId { get; private set; } = null!;
    public string ProductName { get; private set; } = null!;
    public Money UnitPrice { get; private set; } = null!;
    public int Quantity { get; private set; }
    public Money TotalPrice => UnitPrice * Quantity;

    private OrderItem() { } // EF Core

    private OrderItem(
        Guid orderId,
        string productId,
        string productName,
        Money unitPrice,
        int quantity)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        ProductId = productId;
        ProductName = productName;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public static OrderItem Create(
        Guid orderId,
        string productId,
        string productName,
        Money unitPrice,
        int quantity)
    {
        if (string.IsNullOrWhiteSpace(productId))
            throw new DomainException("Product ID is required");

        if (string.IsNullOrWhiteSpace(productName))
            throw new DomainException("Product name is required");

        if (unitPrice is null)
            throw new DomainException("Unit price is required");

        if (quantity <= 0)
            throw new DomainException("Quantity must be greater than zero");

        return new OrderItem(orderId, productId, productName, unitPrice, quantity);
    }

    public void UpdateQuantity(int newQuantity)
    {
        if (newQuantity <= 0)
            throw new DomainException("Quantity must be greater than zero");

        Quantity = newQuantity;
    }
}
