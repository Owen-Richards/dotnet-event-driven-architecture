using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using OrderService.Application.DTOs;
using Xunit;

namespace OrderService.IntegrationTests.Controllers;

/// <summary>
/// Integration tests for OrdersController.
/// </summary>
[Collection("Integration")]
public class OrdersControllerTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public OrdersControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CreateOrder_WithValidData_ShouldReturnCreated()
    {
        // Arrange
        var request = CreateValidOrderRequest();

        // Act
        var response = await _client.PostAsJsonAsync("/api/orders", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var order = await response.Content.ReadFromJsonAsync<OrderDto>(JsonOptions);
        order.Should().NotBeNull();
        order!.CustomerId.Should().Be(request.CustomerId);
        order.Items.Should().HaveCount(request.Items.Count);
        order.OrderNumber.Should().StartWith("ORD-");
    }

    [Fact]
    public async Task CreateOrder_WithInvalidData_ShouldReturnBadRequest()
    {
        // Arrange
        var request = new
        {
            CustomerId = Guid.Empty, // Invalid
            ShippingAddress = new
            {
                Street = "123 Main St",
                City = "City",
                State = "State",
                Country = "Country",
                ZipCode = "12345"
            },
            Items = Array.Empty<object>() // No items
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/orders", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetOrder_WhenExists_ShouldReturnOrder()
    {
        // Arrange
        var createRequest = CreateValidOrderRequest();
        var createResponse = await _client.PostAsJsonAsync("/api/orders", createRequest);
        var createdOrder = await createResponse.Content.ReadFromJsonAsync<OrderDto>(JsonOptions);

        // Act
        var response = await _client.GetAsync($"/api/orders/{createdOrder!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var order = await response.Content.ReadFromJsonAsync<OrderDto>(JsonOptions);
        order.Should().NotBeNull();
        order!.Id.Should().Be(createdOrder.Id);
    }

    [Fact]
    public async Task GetOrder_WhenNotExists_ShouldReturnNotFound()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync($"/api/orders/{nonExistentId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetOrders_ShouldReturnPagedResults()
    {
        // Arrange - Create multiple orders
        for (int i = 0; i < 3; i++)
        {
            await _client.PostAsJsonAsync("/api/orders", CreateValidOrderRequest());
        }

        // Act
        var response = await _client.GetAsync("/api/orders?pageNumber=1&pageSize=2");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<PagedResult<OrderDto>>(JsonOptions);
        result.Should().NotBeNull();
        result!.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(3);
        result.HasNextPage.Should().BeTrue();
    }

    [Fact]
    public async Task GetCustomerOrders_ShouldReturnOnlyCustomerOrders()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var request = CreateValidOrderRequest() with { CustomerId = customerId };
        await _client.PostAsJsonAsync("/api/orders", request);
        await _client.PostAsJsonAsync("/api/orders", request);

        // Create order for different customer
        await _client.PostAsJsonAsync("/api/orders", CreateValidOrderRequest());

        // Act
        var response = await _client.GetAsync($"/api/orders/customer/{customerId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var orders = await response.Content.ReadFromJsonAsync<List<OrderDto>>(JsonOptions);
        orders.Should().NotBeNull();
        orders!.Should().HaveCount(2);
        orders.Should().OnlyContain(o => o.CustomerId == customerId);
    }

    [Fact]
    public async Task CancelOrder_WhenPending_ShouldSucceed()
    {
        // Arrange
        var createRequest = CreateValidOrderRequest();
        var createResponse = await _client.PostAsJsonAsync("/api/orders", createRequest);
        var createdOrder = await createResponse.Content.ReadFromJsonAsync<OrderDto>(JsonOptions);

        var cancelRequest = new { Reason = "Customer changed mind" };

        // Act
        var response = await _client.PostAsJsonAsync(
            $"/api/orders/{createdOrder!.Id}/cancel",
            cancelRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify order is cancelled
        var getResponse = await _client.GetAsync($"/api/orders/{createdOrder.Id}");
        var order = await getResponse.Content.ReadFromJsonAsync<OrderDto>(JsonOptions);
        order!.Status.Should().Be(Domain.Enums.OrderStatus.Cancelled);
    }

    [Fact]
    public async Task CancelOrder_WithoutReason_ShouldReturnBadRequest()
    {
        // Arrange
        var createRequest = CreateValidOrderRequest();
        var createResponse = await _client.PostAsJsonAsync("/api/orders", createRequest);
        var createdOrder = await createResponse.Content.ReadFromJsonAsync<OrderDto>(JsonOptions);

        var cancelRequest = new { Reason = "" };

        // Act
        var response = await _client.PostAsJsonAsync(
            $"/api/orders/{createdOrder!.Id}/cancel",
            cancelRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static CreateOrderRequestDto CreateValidOrderRequest()
    {
        return new CreateOrderRequestDto
        {
            CustomerId = Guid.NewGuid(),
            ShippingAddress = new AddressDto
            {
                Street = "123 Main St",
                City = "New York",
                State = "NY",
                Country = "USA",
                ZipCode = "10001"
            },
            Items = new List<CreateOrderItemRequestDto>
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
}

// DTOs for request serialization
internal record CreateOrderRequestDto
{
    public Guid CustomerId { get; init; }
    public AddressDto ShippingAddress { get; init; } = null!;
    public AddressDto? BillingAddress { get; init; }
    public string? Notes { get; init; }
    public IReadOnlyList<CreateOrderItemRequestDto> Items { get; init; } = Array.Empty<CreateOrderItemRequestDto>();
}

internal record CreateOrderItemRequestDto
{
    public string ProductId { get; init; } = null!;
    public string ProductName { get; init; } = null!;
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
}
