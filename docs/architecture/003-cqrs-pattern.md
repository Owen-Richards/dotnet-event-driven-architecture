# ADR 003: CQRS Pattern Implementation

## Status

Accepted

## Context

As the application grows, we need a pattern that:

- Clearly separates read and write operations
- Allows independent scaling of reads vs writes
- Supports different data models for queries vs commands
- Facilitates testing and maintenance

## Decision

We will implement Command Query Responsibility Segregation (CQRS) using MediatR as the mediator library.

### Pattern Structure

```
┌─────────────────────────────────────────────────────────────┐
│                        API Layer                             │
└─────────────────────────────────────────────────────────────┘
                    │                     │
         Command    │                     │    Query
                    ▼                     ▼
┌─────────────────────────┐   ┌─────────────────────────┐
│      IRequest<T>        │   │      IRequest<T>        │
│   (CreateOrderCommand)  │   │    (GetOrderQuery)      │
└─────────────────────────┘   └─────────────────────────┘
                    │                     │
                    │    MediatR          │
                    ▼    Pipeline         ▼
┌─────────────────────────┐   ┌─────────────────────────┐
│   IRequestHandler<T>    │   │   IRequestHandler<T>    │
│ (CreateOrderHandler)    │   │  (GetOrderHandler)      │
└─────────────────────────┘   └─────────────────────────┘
                    │                     │
                    │                     │  Read from cache
         Write      │                     │  or optimized
                    ▼                     ▼  read model
┌─────────────────────────┐   ┌─────────────────────────┐
│      Domain Model       │   │      Read Model         │
│     (Aggregates)        │   │        (DTOs)           │
└─────────────────────────┘   └─────────────────────────┘
```

### Command Design

Commands represent intent to change state:

```csharp
public record CreateOrderCommand : IRequest<Result<OrderDto>>
{
    public Guid CustomerId { get; init; }
    public AddressDto ShippingAddress { get; init; }
    public IReadOnlyList<CreateOrderItemCommand> Items { get; init; }
}
```

### Query Design

Queries retrieve data without side effects:

```csharp
public record GetOrderQuery : IRequest<Result<OrderDto>>
{
    public Guid OrderId { get; init; }
}
```

### Pipeline Behaviors

MediatR pipeline behaviors provide cross-cutting concerns:

1. **LoggingBehavior**: Request/response logging with timing
2. **ValidationBehavior**: FluentValidation integration
3. **CachingBehavior**: Query result caching (future)
4. **TransactionBehavior**: Automatic transaction handling (future)

```
Request → Logging → Validation → Handler → Logging → Response
```

## Consequences

### Positive

- **Separation of Concerns**: Read and write models can evolve independently
- **Testability**: Handlers are easily unit tested
- **Scalability**: Can optimize read/write paths separately
- **Single Responsibility**: Each handler has one job
- **Cross-Cutting Concerns**: Pipeline behaviors handle logging, validation, etc.

### Negative

- **Complexity**: More classes and indirection
- **Overhead**: Request/handler mapping has minor performance cost
- **Consistency**: Need to manage eventual consistency if using separate read stores

### Neutral

- Not using separate read/write databases (simplified CQRS)
- Event sourcing not implemented (could be added later)

## Implementation Examples

### Command Handler

```csharp
public class CreateOrderCommandHandler
    : IRequestHandler<CreateOrderCommand, Result<OrderDto>>
{
    public async Task<Result<OrderDto>> Handle(
        CreateOrderCommand request,
        CancellationToken ct)
    {
        // Domain operations
        var order = Order.Create(...);
        order.AddItem(...);
        order.Submit();

        // Persistence
        await _unitOfWork.Orders.AddAsync(order, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        // Event publishing
        await _eventPublisher.PublishManyAsync(order.DomainEvents, ct);

        return Result.Success(order.ToDto());
    }
}
```

### Query Handler with Caching

```csharp
public class GetOrderQueryHandler
    : IRequestHandler<GetOrderQuery, Result<OrderDto>>
{
    public async Task<Result<OrderDto>> Handle(
        GetOrderQuery request,
        CancellationToken ct)
    {
        // Try cache first
        var cached = await _cache.GetAsync<OrderDto>($"order:{request.OrderId}");
        if (cached != null) return Result.Success(cached);

        // Fall back to database
        var order = await _repository.GetByIdAsync(request.OrderId, ct);
        if (order == null) return Result.Failure<OrderDto>("Not found");

        var dto = order.ToDto();

        // Cache for future requests
        await _cache.SetAsync($"order:{request.OrderId}", dto, TimeSpan.FromMinutes(5));

        return Result.Success(dto);
    }
}
```

## References

- [CQRS Pattern - Martin Fowler](https://martinfowler.com/bliki/CQRS.html)
- [MediatR](https://github.com/jbogard/MediatR)
- [Implementing CQRS in .NET](https://docs.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/)
