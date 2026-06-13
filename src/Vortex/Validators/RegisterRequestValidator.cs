using FluentValidation;
using Vortex.DTOs.Request;

namespace Vortex.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6);
        RuleFor(x => x.FirstName).NotEmpty();
        RuleFor(x => x.LastName).NotEmpty();
        RuleFor(x => x.Role).IsInEnum();
        RuleFor(x => x.DocumentNumber)
            .NotEmpty().WithMessage("DocumentNumber is required.")
            .MinimumLength(5).WithMessage("DocumentNumber must be at least 5 characters.")
            .MaximumLength(20).WithMessage("DocumentNumber must be at most 20 characters.")
            .Matches("^[a-zA-Z0-9]+$").WithMessage("DocumentNumber must contain only alphanumeric characters.");
    }
}
