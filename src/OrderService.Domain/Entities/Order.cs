using OrderService.Domain.Common;
using OrderService.Domain.Enums;
using OrderService.Domain.Events;
using OrderService.Domain.Exceptions;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Entities;

/// <summary>
/// Order aggregate root.
/// Encapsulates all order-related business logic and maintains invariants.
/// </summary>
public sealed class Order : AggregateRoot<Guid>
{
    private readonly List<OrderItem> _items = new();

    public string OrderNumber { get; private set; } = null!;
    public CustomerId CustomerId { get; private set; } = null!;
    public Address ShippingAddress { get; private set; } = null!;
    public Address? BillingAddress { get; private set; }
    public OrderStatus Status { get; private set; }
    public Money TotalAmount { get; private set; } = null!;
    public string? Notes { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    private Order() { } // EF Core

    private Order(
        CustomerId customerId,
        Address shippingAddress,
        Address? billingAddress,
        string? notes)
    {
        Id = Guid.NewGuid();
        OrderNumber = GenerateOrderNumber();
        CustomerId = customerId;
        ShippingAddress = shippingAddress;
        // Copy rather than share: EF Core cannot track one owned instance under two navigations.
        BillingAddress = billingAddress ?? Address.Create(
            shippingAddress.Street,
            shippingAddress.City,
            shippingAddress.State,
            shippingAddress.Country,
            shippingAddress.ZipCode);
        Status = OrderStatus.Draft;
        Notes = notes;
        TotalAmount = Money.Zero();
    }

    public static Order Create(
        CustomerId customerId,
        Address shippingAddress,
        Address? billingAddress = null,
        string? notes = null)
    {
        if (customerId is null)
            throw new DomainException("Customer ID is required");

        if (shippingAddress is null)
            throw new DomainException("Shipping address is required");

        var order = new Order(customerId, shippingAddress, billingAddress, notes);

        return order;
    }

    public void AddItem(string productId, string productName, Money unitPrice, int quantity)
    {
        EnsureOrderIsModifiable();

        var existingItem = _items.FirstOrDefault(i => i.ProductId == productId);

        if (existingItem is not null)
        {
            existingItem.UpdateQuantity(existingItem.Quantity + quantity);
        }
        else
        {
            var item = OrderItem.Create(Id, productId, productName, unitPrice, quantity);
            _items.Add(item);
        }

        RecalculateTotal();
        IncrementVersion();
    }

    public void RemoveItem(string productId)
    {
        EnsureOrderIsModifiable();

        var item = _items.FirstOrDefault(i => i.ProductId == productId);

        if (item is null)
            throw new DomainException($"Product {productId} not found in order");

        _items.Remove(item);
        RecalculateTotal();
        IncrementVersion();
    }

    public void UpdateItemQuantity(string productId, int newQuantity)
    {
        EnsureOrderIsModifiable();

        var item = _items.FirstOrDefault(i => i.ProductId == productId);

        if (item is null)
            throw new DomainException($"Product {productId} not found in order");

        item.UpdateQuantity(newQuantity);
        RecalculateTotal();
        IncrementVersion();
    }

    public void Submit()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Only draft orders can be submitted");

        if (_items.Count == 0)
            throw new DomainException("Cannot submit an order with no items");

        Status = OrderStatus.Pending;
        IncrementVersion();

        AddDomainEvent(new OrderCreatedEvent(
            Id,
            OrderNumber,
            CustomerId.Value,
            TotalAmount.Amount,
            TotalAmount.Currency,
            _items.Select(i => new OrderCreatedEvent.OrderItemData(
                i.ProductId,
                i.ProductName,
                i.Quantity,
                i.UnitPrice.Amount
            )).ToList()
        ));
    }

    public void Confirm()
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Only pending orders can be confirmed");

        Status = OrderStatus.Confirmed;
        IncrementVersion();

        AddDomainEvent(new OrderConfirmedEvent(Id, OrderNumber));
    }

    public void StartProcessing()
    {
        if (Status != OrderStatus.Confirmed)
            throw new DomainException("Only confirmed orders can start processing");

        Status = OrderStatus.Processing;
        IncrementVersion();
    }

    public void Ship(string trackingNumber)
    {
        if (Status != OrderStatus.Processing)
            throw new DomainException("Only processing orders can be shipped");

        if (string.IsNullOrWhiteSpace(trackingNumber))
            throw new DomainException("Tracking number is required");

        Status = OrderStatus.Shipped;
        IncrementVersion();

        AddDomainEvent(new OrderShippedEvent(Id, OrderNumber, trackingNumber));
    }

    public void MarkAsDelivered()
    {
        if (Status != OrderStatus.Shipped)
            throw new DomainException("Only shipped orders can be marked as delivered");

        Status = OrderStatus.Delivered;
        IncrementVersion();
    }

    public void Complete()
    {
        if (Status != OrderStatus.Delivered)
            throw new DomainException("Only delivered orders can be completed");

        Status = OrderStatus.Completed;
        IncrementVersion();

        AddDomainEvent(new OrderCompletedEvent(Id, OrderNumber, CustomerId.Value));
    }

    public void Cancel(string reason)
    {
        if (Status is OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Completed)
            throw new DomainException("Cannot cancel an order that has been shipped or completed");

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Cancellation reason is required");

        Status = OrderStatus.Cancelled;
        IncrementVersion();

        AddDomainEvent(new OrderCancelledEvent(Id, OrderNumber, reason));
    }

    public void UpdateShippingAddress(Address newAddress)
    {
        EnsureOrderIsModifiable();

        ShippingAddress = newAddress ?? throw new DomainException("Shipping address is required");
        IncrementVersion();
    }

    private void EnsureOrderIsModifiable()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Order can only be modified in draft status");
    }

    private void RecalculateTotal()
    {
        TotalAmount = _items.Aggregate(
            Money.Zero(),
            (total, item) => total + item.TotalPrice
        );
    }

    private static string GenerateOrderNumber()
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture);
        var random = Random.Shared.Next(1000, 9999);
        return $"ORD-{timestamp}-{random}";
    }
}
