namespace OrderService.Domain.Common;

/// <summary>
/// Base class for aggregate roots.
/// Aggregate roots are the entry points to aggregates and maintain consistency boundaries.
/// </summary>
public abstract class AggregateRoot<TId> : Entity<TId> where TId : notnull
{
    public DateTime CreatedAt { get; protected set; }
    public DateTime? UpdatedAt { get; protected set; }
    public int Version { get; protected set; }

    protected AggregateRoot()
    {
        CreatedAt = DateTime.UtcNow;
        Version = 1;
    }

    protected void IncrementVersion()
    {
        Version++;
        UpdatedAt = DateTime.UtcNow;
    }
}
