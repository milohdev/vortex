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
        RuleFor(x => x.DocumentNumber).NotEmpty().WithMessage("DocumentNumber is required.");
    }
}
