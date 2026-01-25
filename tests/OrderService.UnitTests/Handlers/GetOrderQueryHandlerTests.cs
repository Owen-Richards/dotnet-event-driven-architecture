using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using OrderService.Application.Common;
using OrderService.Application.DTOs;
using OrderService.Application.Handlers;
using OrderService.Application.Queries;
using OrderService.Domain.Entities;
using OrderService.Domain.Interfaces;
using OrderService.Domain.ValueObjects;
using Xunit;

namespace OrderService.UnitTests.Handlers;

public class GetOrderQueryHandlerTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IOrderRepository> _orderRepositoryMock;
    private readonly Mock<ICacheService> _cacheServiceMock;
    private readonly Mock<ILogger<GetOrderQueryHandler>> _loggerMock;
    private readonly GetOrderQueryHandler _handler;

    public GetOrderQueryHandlerTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _orderRepositoryMock = new Mock<IOrderRepository>();
        _cacheServiceMock = new Mock<ICacheService>();
        _loggerMock = new Mock<ILogger<GetOrderQueryHandler>>();

        _unitOfWorkMock.Setup(u => u.Orders).Returns(_orderRepositoryMock.Object);

        _handler = new GetOrderQueryHandler(
            _unitOfWorkMock.Object,
            _cacheServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_WhenOrderExistsInCache_ShouldReturnFromCache()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var cachedOrder = new OrderDto
        {
            Id = orderId,
            OrderNumber = "ORD-123",
            CustomerId = Guid.NewGuid()
        };

        _cacheServiceMock
            .Setup(c => c.GetAsync<OrderDto>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedOrder);

        var query = new GetOrderQuery { OrderId = orderId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(cachedOrder);

        _orderRepositoryMock.Verify(
            r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenOrderNotInCache_ShouldReturnFromDatabase()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var order = CreateTestOrder(orderId);

        _cacheServiceMock
            .Setup(c => c.GetAsync<OrderDto>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((OrderDto?)null);

        _orderRepositoryMock
            .Setup(r => r.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        var query = new GetOrderQuery { OrderId = orderId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Id.Should().Be(orderId);

        _orderRepositoryMock.Verify(
            r => r.GetByIdAsync(orderId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenOrderNotInCacheOrDatabase_ShouldCacheResult()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var order = CreateTestOrder(orderId);

        _cacheServiceMock
            .Setup(c => c.GetAsync<OrderDto>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((OrderDto?)null);

        _orderRepositoryMock
            .Setup(r => r.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        var query = new GetOrderQuery { OrderId = orderId };

        // Act
        await _handler.Handle(query, CancellationToken.None);

        // Assert
        _cacheServiceMock.Verify(
            c => c.SetAsync(
                It.Is<string>(s => s.Contains(orderId.ToString())),
                It.IsAny<OrderDto>(),
                It.IsAny<TimeSpan?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenOrderNotFound_ShouldReturnNotFoundFailure()
    {
        // Arrange
        var orderId = Guid.NewGuid();

        _cacheServiceMock
            .Setup(c => c.GetAsync<OrderDto>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((OrderDto?)null);

        _orderRepositoryMock
            .Setup(r => r.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Order?)null);

        var query = new GetOrderQuery { OrderId = orderId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be("NOT_FOUND");
        result.Error.Should().Contain(orderId.ToString());
    }

    [Fact]
    public async Task Handle_WhenExceptionOccurs_ShouldReturnFailure()
    {
        // Arrange
        var orderId = Guid.NewGuid();

        _cacheServiceMock
            .Setup(c => c.GetAsync<OrderDto>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Cache error"));

        var query = new GetOrderQuery { OrderId = orderId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be("INTERNAL_ERROR");
    }

    private static Order CreateTestOrder(Guid orderId)
    {
        var customerId = CustomerId.Create(Guid.NewGuid());
        var address = Address.Create("123 Main St", "City", "State", "Country", "12345");
        var order = Order.Create(customerId, address);

        // Use reflection to set the ID since it's typically generated
        var idProperty = typeof(Order).GetProperty("Id");
        idProperty?.SetValue(order, orderId);

        return order;
    }
}
