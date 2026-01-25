using FluentAssertions;
using OrderService.Domain.Exceptions;
using OrderService.Domain.ValueObjects;
using Xunit;

namespace OrderService.UnitTests.Domain;

public class MoneyTests
{
    [Fact]
    public void Create_WithValidAmount_ShouldCreateMoney()
    {
        // Act
        var money = Money.Create(100.50m, "USD");

        // Assert
        money.Amount.Should().Be(100.50m);
        money.Currency.Should().Be("USD");
    }

    [Fact]
    public void Create_WithNegativeAmount_ShouldThrowDomainException()
    {
        // Act
        var act = () => Money.Create(-10.00m);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Money amount cannot be negative");
    }

    [Fact]
    public void Create_WithInvalidCurrency_ShouldThrowDomainException()
    {
        // Act
        var act = () => Money.Create(10.00m, "INVALID");

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Currency must be a 3-letter ISO code");
    }

    [Fact]
    public void Create_ShouldRoundToTwoDecimalPlaces()
    {
        // Act
        var money = Money.Create(10.999m);

        // Assert
        money.Amount.Should().Be(11.00m);
    }

    [Fact]
    public void Add_SameCurrency_ShouldReturnSum()
    {
        // Arrange
        var money1 = Money.Create(10.00m, "USD");
        var money2 = Money.Create(20.00m, "USD");

        // Act
        var result = money1.Add(money2);

        // Assert
        result.Amount.Should().Be(30.00m);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void Add_DifferentCurrency_ShouldThrowDomainException()
    {
        // Arrange
        var money1 = Money.Create(10.00m, "USD");
        var money2 = Money.Create(20.00m, "EUR");

        // Act
        var act = () => money1.Add(money2);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Cannot perform operation on different currencies: USD and EUR");
    }

    [Fact]
    public void Subtract_SameCurrency_ShouldReturnDifference()
    {
        // Arrange
        var money1 = Money.Create(30.00m, "USD");
        var money2 = Money.Create(10.00m, "USD");

        // Act
        var result = money1.Subtract(money2);

        // Assert
        result.Amount.Should().Be(20.00m);
    }

    [Fact]
    public void Subtract_ResultingInNegative_ShouldThrowDomainException()
    {
        // Arrange
        var money1 = Money.Create(10.00m, "USD");
        var money2 = Money.Create(20.00m, "USD");

        // Act
        var act = () => money1.Subtract(money2);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Resulting money amount cannot be negative");
    }

    [Fact]
    public void Multiply_ShouldReturnProduct()
    {
        // Arrange
        var money = Money.Create(10.50m, "USD");

        // Act
        var result = money.Multiply(3);

        // Assert
        result.Amount.Should().Be(31.50m);
    }

    [Fact]
    public void Zero_ShouldReturnZeroAmount()
    {
        // Act
        var money = Money.Zero("EUR");

        // Assert
        money.Amount.Should().Be(0);
        money.Currency.Should().Be("EUR");
    }

    [Fact]
    public void Equals_SameValues_ShouldBeEqual()
    {
        // Arrange
        var money1 = Money.Create(10.00m, "USD");
        var money2 = Money.Create(10.00m, "USD");

        // Act & Assert
        money1.Should().Be(money2);
        (money1 == money2).Should().BeTrue();
    }

    [Fact]
    public void Equals_DifferentValues_ShouldNotBeEqual()
    {
        // Arrange
        var money1 = Money.Create(10.00m, "USD");
        var money2 = Money.Create(20.00m, "USD");

        // Act & Assert
        money1.Should().NotBe(money2);
        (money1 != money2).Should().BeTrue();
    }

    [Fact]
    public void OperatorPlus_ShouldAddMoneyValues()
    {
        // Arrange
        var money1 = Money.Create(10.00m);
        var money2 = Money.Create(20.00m);

        // Act
        var result = money1 + money2;

        // Assert
        result.Amount.Should().Be(30.00m);
    }

    [Fact]
    public void OperatorMultiply_ShouldMultiplyMoneyByQuantity()
    {
        // Arrange
        var money = Money.Create(10.00m);

        // Act
        var result = money * 5;

        // Assert
        result.Amount.Should().Be(50.00m);
    }

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var money = Money.Create(1234.56m, "USD");

        // Act
        var result = money.ToString();

        // Assert
        result.Should().Be("1234.56 USD");
    }
}
