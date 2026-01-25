using FluentAssertions;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using OrderService.Domain.Events;
using OrderService.Domain.Exceptions;
using OrderService.Domain.ValueObjects;
using Xunit;

namespace OrderService.UnitTests.Domain;

public class OrderTests
{
    private static CustomerId CreateCustomerId() => CustomerId.Create(Guid.NewGuid());

    private static Address CreateAddress() => Address.Create(
        "123 Main St",
        "New York",
        "NY",
        "USA",
        "10001");

    [Fact]
    public void Create_WithValidData_ShouldCreateOrder()
    {
        // Arrange
        var customerId = CreateCustomerId();
        var shippingAddress = CreateAddress();

        // Act
        var order = Order.Create(customerId, shippingAddress);

        // Assert
        order.Should().NotBeNull();
        order.Id.Should().NotBeEmpty();
        order.OrderNumber.Should().StartWith("ORD-");
        order.CustomerId.Should().Be(customerId);
        order.ShippingAddress.Should().Be(shippingAddress);
        order.Status.Should().Be(OrderStatus.Draft);
        order.Items.Should().BeEmpty();
        order.TotalAmount.Amount.Should().Be(0);
    }

    [Fact]
    public void Create_WithNullCustomerId_ShouldThrowDomainException()
    {
        // Arrange
        var shippingAddress = CreateAddress();

        // Act
        var act = () => Order.Create(null!, shippingAddress);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Customer ID is required");
    }

    [Fact]
    public void Create_WithNullShippingAddress_ShouldThrowDomainException()
    {
        // Arrange
        var customerId = CreateCustomerId();

        // Act
        var act = () => Order.Create(customerId, null!);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Shipping address is required");
    }

    [Fact]
    public void AddItem_ToDraftOrder_ShouldAddItemAndRecalculateTotal()
    {
        // Arrange
        var order = Order.Create(CreateCustomerId(), CreateAddress());
        var unitPrice = Money.Create(29.99m);

        // Act
        order.AddItem("PROD-001", "Test Product", unitPrice, 2);

        // Assert
        order.Items.Should().HaveCount(1);
        order.Items.First().ProductId.Should().Be("PROD-001");
        order.Items.First().Quantity.Should().Be(2);
        order.TotalAmount.Amount.Should().Be(59.98m);
    }

    [Fact]
    public void AddItem_WithExistingProduct_ShouldUpdateQuantity()
    {
        // Arrange
        var order = Order.Create(CreateCustomerId(), CreateAddress());
        var unitPrice = Money.Create(10.00m);
        order.AddItem("PROD-001", "Test Product", unitPrice, 2);

        // Act
        order.AddItem("PROD-001", "Test Product", unitPrice, 3);

        // Assert
        order.Items.Should().HaveCount(1);
        order.Items.First().Quantity.Should().Be(5);
        order.TotalAmount.Amount.Should().Be(50.00m);
    }

    [Fact]
    public void RemoveItem_ShouldRemoveItemAndRecalculateTotal()
    {
        // Arrange
        var order = Order.Create(CreateCustomerId(), CreateAddress());
        order.AddItem("PROD-001", "Product 1", Money.Create(10.00m), 1);
        order.AddItem("PROD-002", "Product 2", Money.Create(20.00m), 1);

        // Act
        order.RemoveItem("PROD-001");

        // Assert
        order.Items.Should().HaveCount(1);
        order.Items.First().ProductId.Should().Be("PROD-002");
        order.TotalAmount.Amount.Should().Be(20.00m);
    }

    [Fact]
    public void Submit_DraftOrderWithItems_ShouldChangeToPendingAndRaiseEvent()
    {
        // Arrange
        var order = Order.Create(CreateCustomerId(), CreateAddress());
        order.AddItem("PROD-001", "Test Product", Money.Create(29.99m), 1);

        // Act
        order.Submit();

        // Assert
        order.Status.Should().Be(OrderStatus.Pending);
        order.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<OrderCreatedEvent>();
    }

    [Fact]
    public void Submit_DraftOrderWithoutItems_ShouldThrowDomainException()
    {
        // Arrange
        var order = Order.Create(CreateCustomerId(), CreateAddress());

        // Act
        var act = () => order.Submit();

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Cannot submit an order with no items");
    }

    [Fact]
    public void Submit_NonDraftOrder_ShouldThrowDomainException()
    {
        // Arrange
        var order = Order.Create(CreateCustomerId(), CreateAddress());
        order.AddItem("PROD-001", "Test Product", Money.Create(29.99m), 1);
        order.Submit();

        // Act
        var act = () => order.Submit();

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Only draft orders can be submitted");
    }

    [Fact]
    public void Confirm_PendingOrder_ShouldChangeToConfirmed()
    {
        // Arrange
        var order = Order.Create(CreateCustomerId(), CreateAddress());
        order.AddItem("PROD-001", "Test Product", Money.Create(29.99m), 1);
        order.Submit();
        order.ClearDomainEvents();

        // Act
        order.Confirm();

        // Assert
        order.Status.Should().Be(OrderStatus.Confirmed);
        order.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<OrderConfirmedEvent>();
    }

    [Fact]
    public void Cancel_PendingOrder_ShouldChangeToCancelled()
    {
        // Arrange
        var order = Order.Create(CreateCustomerId(), CreateAddress());
        order.AddItem("PROD-001", "Test Product", Money.Create(29.99m), 1);
        order.Submit();
        order.ClearDomainEvents();

        // Act
        order.Cancel("Customer requested cancellation");

        // Assert
        order.Status.Should().Be(OrderStatus.Cancelled);
        order.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<OrderCancelledEvent>();
    }

    [Fact]
    public void Cancel_ShippedOrder_ShouldThrowDomainException()
    {
        // Arrange
        var order = Order.Create(CreateCustomerId(), CreateAddress());
        order.AddItem("PROD-001", "Test Product", Money.Create(29.99m), 1);
        order.Submit();
        order.Confirm();
        order.StartProcessing();
        order.Ship("TRACK-123");

        // Act
        var act = () => order.Cancel("Want to cancel");

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Cannot cancel an order that has been shipped or completed");
    }

    [Fact]
    public void OrderLifecycle_FullFlow_ShouldTransitionCorrectly()
    {
        // Arrange
        var order = Order.Create(CreateCustomerId(), CreateAddress());
        order.AddItem("PROD-001", "Test Product", Money.Create(29.99m), 1);

        // Act & Assert - Submit
        order.Submit();
        order.Status.Should().Be(OrderStatus.Pending);

        // Confirm
        order.Confirm();
        order.Status.Should().Be(OrderStatus.Confirmed);

        // Start Processing
        order.StartProcessing();
        order.Status.Should().Be(OrderStatus.Processing);

        // Ship
        order.Ship("TRACK-123456");
        order.Status.Should().Be(OrderStatus.Shipped);

        // Deliver
        order.MarkAsDelivered();
        order.Status.Should().Be(OrderStatus.Delivered);

        // Complete
        order.ClearDomainEvents();
        order.Complete();
        order.Status.Should().Be(OrderStatus.Completed);
        order.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<OrderCompletedEvent>();
    }
}
