using FluentValidation;
using OrderService.Application.Commands;

namespace OrderService.Application.Validators;

/// <summary>
/// Validator for SubmitOrderCommand.
/// </summary>
public sealed class SubmitOrderCommandValidator : AbstractValidator<SubmitOrderCommand>
{
    public SubmitOrderCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .NotEmpty()
            .WithMessage("Order ID is required");
    }
}
