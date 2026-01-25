using FluentAssertions;
using OrderService.Domain.Exceptions;
using OrderService.Domain.ValueObjects;
using Xunit;

namespace OrderService.UnitTests.Domain;

public class AddressTests
{
    [Fact]
    public void Create_WithValidData_ShouldCreateAddress()
    {
        // Act
        var address = Address.Create(
            "123 Main St",
            "New York",
            "NY",
            "USA",
            "10001");

        // Assert
        address.Street.Should().Be("123 Main St");
        address.City.Should().Be("New York");
        address.State.Should().Be("NY");
        address.Country.Should().Be("USA");
        address.ZipCode.Should().Be("10001");
    }

    [Theory]
    [InlineData("", "City", "State", "Country", "12345", "Street is required")]
    [InlineData("  ", "City", "State", "Country", "12345", "Street is required")]
    [InlineData("Street", "", "State", "Country", "12345", "City is required")]
    [InlineData("Street", "City", "", "Country", "12345", "State is required")]
    [InlineData("Street", "City", "State", "", "12345", "Country is required")]
    [InlineData("Street", "City", "State", "Country", "", "Zip code is required")]
    public void Create_WithInvalidData_ShouldThrowDomainException(
        string street, string city, string state, string country, string zipCode, string expectedMessage)
    {
        // Act
        var act = () => Address.Create(street, city, state, country, zipCode);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage(expectedMessage);
    }

    [Fact]
    public void Create_ShouldTrimWhitespace()
    {
        // Act
        var address = Address.Create(
            "  123 Main St  ",
            "  New York  ",
            "  NY  ",
            "  USA  ",
            "  10001  ");

        // Assert
        address.Street.Should().Be("123 Main St");
        address.City.Should().Be("New York");
        address.State.Should().Be("NY");
        address.Country.Should().Be("USA");
        address.ZipCode.Should().Be("10001");
    }

    [Fact]
    public void Equals_SameValues_ShouldBeEqual()
    {
        // Arrange
        var address1 = Address.Create("123 Main St", "City", "State", "Country", "12345");
        var address2 = Address.Create("123 Main St", "City", "State", "Country", "12345");

        // Act & Assert
        address1.Should().Be(address2);
        (address1 == address2).Should().BeTrue();
    }

    [Fact]
    public void Equals_DifferentValues_ShouldNotBeEqual()
    {
        // Arrange
        var address1 = Address.Create("123 Main St", "City", "State", "Country", "12345");
        var address2 = Address.Create("456 Other St", "City", "State", "Country", "12345");

        // Act & Assert
        address1.Should().NotBe(address2);
        (address1 != address2).Should().BeTrue();
    }

    [Fact]
    public void ToString_ShouldReturnFormattedAddress()
    {
        // Arrange
        var address = Address.Create("123 Main St", "New York", "NY", "USA", "10001");

        // Act
        var result = address.ToString();

        // Assert
        result.Should().Be("123 Main St, New York, NY 10001, USA");
    }

    [Fact]
    public void GetHashCode_SameValues_ShouldReturnSameHashCode()
    {
        // Arrange
        var address1 = Address.Create("123 Main St", "City", "State", "Country", "12345");
        var address2 = Address.Create("123 Main St", "City", "State", "Country", "12345");

        // Act & Assert
        address1.GetHashCode().Should().Be(address2.GetHashCode());
    }
}
