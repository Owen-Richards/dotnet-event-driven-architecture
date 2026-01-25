# ADR 001: Clean Architecture

## Status

Accepted

## Context

We need to design a maintainable, testable, and scalable microservice architecture for the Order Service. The architecture should support:

- Independent development and testing of business logic
- Easy replacement of infrastructure components
- Clear separation of concerns
- Long-term maintainability

## Decision

We will adopt Clean Architecture (also known as Onion Architecture or Hexagonal Architecture) with the following layers:

### Layer Structure

```
┌─────────────────────────────────────────────────────┐
│                    API Layer                         │
│         (Controllers, Middleware, DTOs)              │
├─────────────────────────────────────────────────────┤
│               Application Layer                      │
│    (Commands, Queries, Handlers, Validators)         │
├─────────────────────────────────────────────────────┤
│                 Domain Layer                         │
│  (Entities, Value Objects, Events, Interfaces)       │
├─────────────────────────────────────────────────────┤
│              Infrastructure Layer                    │
│     (EF Core, Redis, MassTransit, External)          │
└─────────────────────────────────────────────────────┘
```

### Dependency Rule

Dependencies only point inward:
- API depends on Application
- Application depends on Domain
- Infrastructure depends on Application and Domain
- Domain has NO dependencies

### Layer Responsibilities

**Domain Layer**
- Contains enterprise-wide business rules
- Entities and aggregate roots
- Value objects for type safety
- Domain events for decoupling
- Repository interfaces (not implementations)

**Application Layer**
- Contains application-specific business rules
- Orchestrates domain objects
- Defines use cases as Commands/Queries
- Implements CQRS pattern via MediatR
- Validation logic using FluentValidation

**Infrastructure Layer**
- Implements interfaces defined in Domain/Application
- Database access (EF Core + PostgreSQL)
- Caching (Redis)
- Messaging (MassTransit + RabbitMQ)
- External service integrations

**API Layer**
- HTTP request/response handling
- Authentication/Authorization
- Request validation
- Error handling middleware
- API documentation (Swagger)

## Consequences

### Positive

- **Testability**: Business logic can be tested without infrastructure dependencies
- **Flexibility**: Easy to swap out infrastructure components
- **Maintainability**: Clear boundaries prevent spaghetti code
- **Framework Independence**: Core business logic doesn't depend on frameworks

### Negative

- **Learning Curve**: Team needs to understand architectural principles
- **Initial Complexity**: More boilerplate code compared to simple CRUD
- **Mapping Overhead**: DTOs and entity mapping adds some overhead

### Neutral

- Requires discipline to maintain layer boundaries
- May be over-engineered for simple CRUD operations

## References

- [The Clean Architecture - Robert C. Martin](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Clean Architecture with .NET](https://jasontaylor.dev/clean-architecture-getting-started/)
