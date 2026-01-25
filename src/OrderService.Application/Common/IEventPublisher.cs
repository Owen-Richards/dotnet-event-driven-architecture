using OrderService.Domain.Common;

namespace OrderService.Application.Common;

/// <summary>
/// Interface for publishing domain events to external message broker.
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IDomainEvent;

    Task PublishManyAsync(IEnumerable<IDomainEvent> events, CancellationToken cancellationToken = default);
}
