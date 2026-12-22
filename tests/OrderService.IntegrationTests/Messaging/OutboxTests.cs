using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Application.Common;
using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;
using OrderService.Infrastructure.Persistence;
using OrderService.IntegrationTests.Controllers;
using Xunit;

namespace OrderService.IntegrationTests.Messaging;

/// <summary>
/// Checks that an order and its events are stored together, whatever the broker is doing.
/// </summary>
[Collection(IntegrationTestGroup.Name)]
public class OutboxTests : IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public OutboxTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CreateOrder_WhileBrokerIsDown_ShouldDeliverEventAfterRecovery()
    {
        await _factory.StopBrokerAsync();
        Guid messageId;

        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await _client.PostAsJsonAsync(
                "/api/orders", OrdersControllerTests.CreateValidOrderRequest(), timeout.Token);

            response.StatusCode.Should().Be(HttpStatusCode.Created);

            await using var scope = _factory.Services.CreateAsyncScope();
            var waiting = await scope.ServiceProvider.GetRequiredService<OrderDbContext>()
                .Set<OutboxMessage>().ToListAsync();
            messageId = waiting.Should().ContainSingle("the event waits in the database").Subject.MessageId;
        }
        finally
        {
            await _factory.StartBrokerAsync();
        }

        await WaitUntilAsync(async () =>
            await WasConsumedAsync(messageId) && await CountAsync<OutboxMessage>() == 0);
    }

    [Fact]
    public async Task SaveChanges_WhenOrderIsRejected_ShouldNotStoreEvent()
    {
        var order = CreateSubmittedOrder();
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
            context.Add(order);
            await context.SaveChangesAsync();
        }

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
            context.Add(order); // Same primary key, so the database rejects it
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>()
                .PublishManyAsync(order.DomainEvents);

            context.ChangeTracker.Entries<OutboxMessage>().Should().HaveCount(1);
            await context.Invoking(c => c.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();
        }

        (await CountAsync<OutboxMessage>()).Should().Be(0);
        (await CountAsync<OutboxState>()).Should().Be(0);
    }

    private static Order CreateSubmittedOrder()
    {
        var order = Order.Create(
            CustomerId.Create(Guid.NewGuid()),
            Address.Create("123 Main St", "New York", "NY", "USA", "10001"));
        order.AddItem("PROD-001", "Test Product", Money.Create(29.99m), 1);
        order.Submit();
        return order;
    }

    private async Task<int> CountAsync<T>() where T : class
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<OrderDbContext>().Set<T>().CountAsync();
    }

    private async Task<bool> WasConsumedAsync(Guid messageId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<OrderDbContext>()
            .Set<InboxState>().AnyAsync(i => i.MessageId == messageId && i.Consumed != null);
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (!await condition())
        {
            DateTime.UtcNow.Should().BeBefore(deadline, "the event should be delivered after recovery");
            await Task.Delay(250);
        }
    }
}
