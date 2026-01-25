using OrderService.Domain.Common;
using OrderService.Domain.Exceptions;

namespace OrderService.Domain.ValueObjects;

/// <summary>
/// Strongly-typed order identifier.
/// Prevents primitive obsession and ensures type safety.
/// </summary>
public sealed class OrderId : ValueObject
{
    public Guid Value { get; }

    private OrderId(Guid value)
    {
        Value = value;
    }

    public static OrderId Create(Guid value)
    {
        if (value == Guid.Empty)
            throw new DomainException("Order ID cannot be empty");

        return new OrderId(value);
    }

    public static OrderId CreateNew() => new(Guid.NewGuid());

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();

    public static implicit operator Guid(OrderId orderId) => orderId.Value;
}
