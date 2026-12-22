# Event-Driven Order Service

[![CI](https://github.com/Owen-Richards/dotnet-event-driven-architecture/actions/workflows/ci.yml/badge.svg)](https://github.com/Owen-Richards/dotnet-event-driven-architecture/actions/workflows/ci.yml)

An event-driven order service in .NET 8 that shows Clean Architecture, Domain-Driven Design, and CQRS working together. Orders are stored in PostgreSQL, and domain events are published to RabbitMQ through MassTransit.

This is a reference project. It has not run in production.

## Architecture Overview

```mermaid
graph TB
    subgraph "API Layer"
        A[REST API<br/>Controllers]
        B[Middleware<br/>Exception/Logging]
        C[Health Checks]
    end

    subgraph "Application Layer"
        D[Commands<br/>CreateOrder, CancelOrder]
        E[Queries<br/>GetOrder, GetOrders]
        F[Handlers<br/>MediatR]
        G[Validators<br/>FluentValidation]
        H[Behaviors<br/>Logging, Validation]
    end

    subgraph "Domain Layer"
        I[Entities<br/>Order, OrderItem]
        J[Value Objects<br/>Money, Address]
        K[Domain Events<br/>OrderCreated, etc.]
        L[Interfaces<br/>IOrderRepository]
    end

    subgraph "Infrastructure Layer"
        M[EF Core<br/>PostgreSQL]
        N[Redis<br/>Caching]
        O[MassTransit<br/>RabbitMQ]
        P[Consumers<br/>Event Handlers]
    end

    A --> D
    A --> E
    D --> F
    E --> F
    F --> G
    F --> H
    F --> I
    I --> J
    I --> K
    F --> L
    L --> M
    F --> N
    K --> O
    O --> P
```

## Project Structure

```
/src
  /OrderService.Domain          # Entities, Value Objects, Domain Events, Interfaces
  /OrderService.Application     # Commands, Queries, Handlers (MediatR), Validators
  /OrderService.Infrastructure  # EF Core, Redis, MassTransit
  /OrderService.API             # Controllers, Middleware, Program.cs
/tests
  /OrderService.UnitTests       # Domain and Application layer tests
  /OrderService.IntegrationTests # API and Integration tests
/docs
  /architecture                 # ADRs, diagrams
/docker
  docker-compose.yml            # PostgreSQL, Redis, RabbitMQ
```

## Key Features

- **Clean Architecture**: Clear separation of concerns with dependency inversion
- **Domain-Driven Design**: Rich domain model with entities, value objects, and aggregates
- **CQRS Pattern**: Separate command and query models via MediatR
- **Event-Driven**: Domain events with MassTransit/RabbitMQ integration
- **Distributed Caching**: Redis for high-performance caching
- **Observability**: OpenTelemetry tracing and metrics
- **Health Checks**: Comprehensive health endpoints for Kubernetes
- **CI/CD**: GitHub Actions workflow with Docker publishing

## Technology Stack

| Component | Technology |
|-----------|------------|
| Framework | .NET 8 |
| Database | PostgreSQL 16 |
| ORM | Entity Framework Core 8 |
| Caching | Redis 7 |
| Messaging | RabbitMQ 3.12 + MassTransit |
| Validation | FluentValidation |
| CQRS | MediatR |
| Observability | OpenTelemetry, Serilog |
| Testing | xUnit, FluentAssertions, Testcontainers |
| Containerization | Docker, Docker Compose |

## Getting Started

### Prerequisites

- .NET 8 SDK
- Docker & Docker Compose
- (Optional) Visual Studio 2022 or VS Code

### Quick Start

1. **Clone the repository**
   ```bash
   git clone https://github.com/Owen-Richards/dotnet-event-driven-architecture.git
   cd dotnet-event-driven-architecture
   ```

2. **Start infrastructure services**
   ```bash
   cd docker
   docker compose up -d postgres redis rabbitmq
   ```

3. **Run the API**
   ```bash
   cd src/OrderService.API
   dotnet run
   ```

4. **Access the API**
   - Swagger UI: http://localhost:5000/swagger
   - Health Check: http://localhost:5000/health

### Run with Docker Compose

```bash
cd docker
docker compose up -d
```

This starts:
- Order Service API on port 5000
- PostgreSQL on port 5432
- Redis on port 6379
- RabbitMQ on ports 5672 (AMQP) and 15672 (Management UI)

### Run Tests

```bash
# Unit tests
dotnet test tests/OrderService.UnitTests

# Integration tests (requires Docker)
dotnet test tests/OrderService.IntegrationTests
```

## API Endpoints

### Orders

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/orders` | Get paginated orders |
| GET | `/api/orders/{id}` | Get order by ID |
| GET | `/api/orders/customer/{customerId}` | Get customer orders |
| POST | `/api/orders` | Create new order |
| POST | `/api/orders/{id}/submit` | Submit draft order |
| POST | `/api/orders/{id}/cancel` | Cancel order |

### Health Checks

| Endpoint | Description |
|----------|-------------|
| `/health/live` | Liveness probe |
| `/health/ready` | Readiness probe (checks dependencies) |
| `/health` | Detailed health status |

## Domain Model

```mermaid
classDiagram
    class Order {
        +Guid Id
        +string OrderNumber
        +CustomerId CustomerId
        +Address ShippingAddress
        +OrderStatus Status
        +Money TotalAmount
        +List~OrderItem~ Items
        +Submit()
        +Confirm()
        +Ship(trackingNumber)
        +Complete()
        +Cancel(reason)
    }

    class OrderItem {
        +Guid Id
        +string ProductId
        +string ProductName
        +Money UnitPrice
        +int Quantity
        +Money TotalPrice
    }

    class Money {
        +decimal Amount
        +string Currency
        +Add(Money)
        +Subtract(Money)
        +Multiply(int)
    }

    class Address {
        +string Street
        +string City
        +string State
        +string Country
        +string ZipCode
    }

    Order "1" *-- "*" OrderItem
    Order *-- Address
    Order *-- Money
    OrderItem *-- Money
```

## Order State Machine

```mermaid
stateDiagram-v2
    [*] --> Draft: Create
    Draft --> Pending: Submit
    Pending --> Confirmed: Confirm
    Confirmed --> Processing: StartProcessing
    Processing --> Shipped: Ship
    Shipped --> Delivered: MarkDelivered
    Delivered --> Completed: Complete
    Completed --> [*]

    Draft --> Cancelled: Cancel
    Pending --> Cancelled: Cancel
    Confirmed --> Cancelled: Cancel
    Processing --> Cancelled: Cancel
    Cancelled --> [*]
```

## Event Flow

```mermaid
sequenceDiagram
    participant C as Client
    participant API as API
    participant H as Handler
    participant DB as PostgreSQL
    participant R as Redis
    participant MQ as RabbitMQ
    participant Con as Consumer

    C->>API: POST /api/orders
    API->>H: CreateOrderCommand
    H->>DB: Save Order
    H->>R: Invalidate Cache
    H->>MQ: Publish OrderCreatedEvent
    MQ->>Con: Consume Event
    Con->>Con: Process (email, inventory, etc.)
    H->>API: Return OrderDto
    API->>C: 201 Created
```

## Configuration

### Environment Variables

| Variable | Description | Default |
|----------|-------------|---------|
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string | localhost |
| `ConnectionStrings__Redis` | Redis connection string | localhost:6379 |
| `RabbitMQ__Host` | RabbitMQ host | localhost |
| `RabbitMQ__Username` | RabbitMQ username | guest |
| `RabbitMQ__Password` | RabbitMQ password | guest |
| `OpenTelemetry__Endpoint` | OTLP collector endpoint | localhost:4317 |

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=orderservice;Username=postgres;Password=postgres",
    "Redis": "localhost:6379"
  },
  "RabbitMQ": {
    "Host": "localhost",
    "Username": "guest",
    "Password": "guest"
  }
}
```

## Observability

### Logging

Structured logging with Serilog:

```csharp
[14:30:15 INF] Creating order for customer a1b2c3d4-...
[14:30:15 INF] Order ORD-20240115-1234 created successfully
```

### Tracing

OpenTelemetry traces are exported to:
- Console (development)
- OTLP Collector (production)

### Metrics

OpenTelemetry request and HTTP client metrics are exported to the console and to an OTLP collector.

## Limitations

- **No outbox.** Events are published after the database commit, so a crash between the two loses the event. A transactional outbox is the next thing to add.
- **Cache invalidation by pattern is a stub.** `RemoveByPatternAsync` only logs, so cached customer lists expire by TTL.
- **No authentication.** Every endpoint is open.

## Testing

| Layer | Type | What is covered |
|-------|------|-----------------|
| Domain | Unit | Order, Money, and Address rules |
| Application | Unit | Create and get handlers, create validator |
| API | Integration | Order endpoints against real PostgreSQL, Redis, and RabbitMQ (Testcontainers) |

There are 60 unit tests and 8 integration tests, and both suites run in CI.

## Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Acknowledgments

- [Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) by Robert C. Martin
- [Domain-Driven Design](https://domainlanguage.com/ddd/) by Eric Evans
- [MediatR](https://github.com/jbogard/MediatR) by Jimmy Bogard
- [MassTransit](https://masstransit-project.com/) by Chris Patterson
