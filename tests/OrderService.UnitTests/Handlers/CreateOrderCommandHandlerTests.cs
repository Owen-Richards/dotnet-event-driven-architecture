using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using OrderService.Application.Commands;
using OrderService.Application.Common;
using OrderService.Application.DTOs;
using OrderService.Application.Handlers;
using OrderService.Domain.Entities;
using OrderService.Domain.Interfaces;
using Xunit;

namespace OrderService.UnitTests.Handlers;

public class CreateOrderCommandHandlerTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IOrderRepository> _orderRepositoryMock;
    private readonly Mock<IEventPublisher> _eventPublisherMock;
    private readonly Mock<ICacheService> _cacheServiceMock;
    private readonly Mock<ILogger<CreateOrderCommandHandler>> _loggerMock;
    private readonly CreateOrderCommandHandler _handler;

    public CreateOrderCommandHandlerTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _orderRepositoryMock = new Mock<IOrderRepository>();
        _eventPublisherMock = new Mock<IEventPublisher>();
        _cacheServiceMock = new Mock<ICacheService>();
        _loggerMock = new Mock<ILogger<CreateOrderCommandHandler>>();

        _unitOfWorkMock.Setup(u => u.Orders).Returns(_orderRepositoryMock.Object);

        _handler = new CreateOrderCommandHandler(
            _unitOfWorkMock.Object,
            _eventPublisherMock.Object,
            _cacheServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateOrderAndReturnSuccess()
    {
        // Arrange
        var command = CreateValidCommand();

        _orderRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.CustomerId.Should().Be(command.CustomerId);
        result.Value.Items.Should().HaveCount(command.Items.Count);

        _orderRepositoryMock.Verify(
            r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWorkMock.Verify(
            u => u.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _eventPublisherMock.Verify(
            e => e.PublishManyAsync(It.IsAny<IEnumerable<OrderService.Domain.Common.IDomainEvent>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldInvalidateCache()
    {
        // Arrange
        var command = CreateValidCommand();

        _orderRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _cacheServiceMock.Verify(
            c => c.RemoveByPatternAsync(It.Is<string>(s => s.Contains(command.CustomerId.ToString())), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithMultipleItems_ShouldCalculateTotalCorrectly()
    {
        // Arrange
        var command = new CreateOrderCommand
        {
            CustomerId = Guid.NewGuid(),
            ShippingAddress = CreateValidAddress(),
            Items = new List<CreateOrderItemCommand>
            {
                new() { ProductId = "PROD-1", ProductName = "Product 1", UnitPrice = 10.00m, Quantity = 2 },
                new() { ProductId = "PROD-2", ProductName = "Product 2", UnitPrice = 25.00m, Quantity = 1 }
            }
        };

        _orderRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.TotalAmount.Should().Be(45.00m); // (10 * 2) + (25 * 1) = 45
    }

    [Fact]
    public async Task Handle_WhenRepositoryThrowsException_ShouldReturnFailure()
    {
        // Arrange
        var command = CreateValidCommand();

        _orderRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be("INTERNAL_ERROR");
    }

    private static CreateOrderCommand CreateValidCommand()
    {
        return new CreateOrderCommand
        {
            CustomerId = Guid.NewGuid(),
            ShippingAddress = CreateValidAddress(),
            Items = new List<CreateOrderItemCommand>
            {
                new()
                {
                    ProductId = "PROD-001",
                    ProductName = "Test Product",
                    UnitPrice = 29.99m,
                    Quantity = 1
                }
            }
        };
    }

    private static AddressDto CreateValidAddress()
    {
        return new AddressDto
        {
            Street = "123 Main St",
            City = "New York",
            State = "NY",
            Country = "USA",
            ZipCode = "10001"
        };
    }
}
