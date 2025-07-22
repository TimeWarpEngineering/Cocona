using FluentValidation;
using GettingStarted.MediatorCommands.Commands;

namespace GettingStarted.MediatorCommands.Validators;

/// <summary>
/// Validator for CreateUserCommand using FluentValidation.
/// </summary>
public class CreateUserValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .Length(2, 50).WithMessage("Name must be between 2 and 50 characters");
            
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Invalid email format");
            
        RuleFor(x => x.Age)
            .InclusiveBetween(1, 150).WithMessage("Age must be between 1 and 150");
    }
}