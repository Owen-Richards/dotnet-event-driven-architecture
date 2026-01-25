using FluentAssertions;
using FluentValidation.TestHelper;
using OrderService.Application.Commands;
using OrderService.Application.DTOs;
using OrderService.Application.Validators;
using Xunit;

namespace OrderService.UnitTests.Validators;

public class CreateOrderCommandValidatorTests
{
    private readonly CreateOrderCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_ShouldNotHaveErrors()
    {
        // Arrange
        var command = CreateValidCommand();

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyCustomerId_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand() with { CustomerId = Guid.Empty };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.CustomerId)
            .WithErrorMessage("Customer ID is required");
    }

    [Fact]
    public void Validate_NullShippingAddress_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand() with { ShippingAddress = null! };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ShippingAddress)
            .WithErrorMessage("Shipping address is required");
    }

    [Fact]
    public void Validate_EmptyStreet_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand() with
        {
            ShippingAddress = new AddressDto
            {
                Street = "",
                City = "City",
                State = "State",
                Country = "Country",
                ZipCode = "12345"
            }
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ShippingAddress.Street)
            .WithErrorMessage("Street is required");
    }

    [Fact]
    public void Validate_StreetExceedsMaxLength_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand() with
        {
            ShippingAddress = new AddressDto
            {
                Street = new string('a', 201),
                City = "City",
                State = "State",
                Country = "Country",
                ZipCode = "12345"
            }
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ShippingAddress.Street)
            .WithErrorMessage("Street must not exceed 200 characters");
    }

    [Fact]
    public void Validate_EmptyItems_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand() with { Items = Array.Empty<CreateOrderItemCommand>() };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Items)
            .WithErrorMessage("At least one item is required");
    }

    [Fact]
    public void Validate_ItemWithEmptyProductId_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand() with
        {
            Items = new List<CreateOrderItemCommand>
            {
                new()
                {
                    ProductId = "",
                    ProductName = "Product",
                    UnitPrice = 10.00m,
                    Quantity = 1
                }
            }
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Items[0].ProductId")
            .WithErrorMessage("Product ID is required");
    }

    [Fact]
    public void Validate_ItemWithZeroQuantity_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand() with
        {
            Items = new List<CreateOrderItemCommand>
            {
                new()
                {
                    ProductId = "PROD-001",
                    ProductName = "Product",
                    UnitPrice = 10.00m,
                    Quantity = 0
                }
            }
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Items[0].Quantity")
            .WithErrorMessage("Quantity must be greater than zero");
    }

    [Fact]
    public void Validate_ItemWithNegativePrice_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand() with
        {
            Items = new List<CreateOrderItemCommand>
            {
                new()
                {
                    ProductId = "PROD-001",
                    ProductName = "Product",
                    UnitPrice = -10.00m,
                    Quantity = 1
                }
            }
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Items[0].UnitPrice")
            .WithErrorMessage("Unit price must be greater than zero");
    }

    [Fact]
    public void Validate_ItemQuantityExceedsMax_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand() with
        {
            Items = new List<CreateOrderItemCommand>
            {
                new()
                {
                    ProductId = "PROD-001",
                    ProductName = "Product",
                    UnitPrice = 10.00m,
                    Quantity = 1001
                }
            }
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Items[0].Quantity")
            .WithErrorMessage("Quantity must not exceed 1000");
    }

    [Fact]
    public void Validate_NotesExceedsMaxLength_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand() with { Notes = new string('a', 1001) };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Notes)
            .WithErrorMessage("Notes must not exceed 1000 characters");
    }

    private static CreateOrderCommand CreateValidCommand()
    {
        return new CreateOrderCommand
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
            Items = new List<CreateOrderItemCommand>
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
