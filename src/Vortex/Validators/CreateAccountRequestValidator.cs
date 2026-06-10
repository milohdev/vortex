using FluentValidation;
using Vortex.DTOs.Request;

namespace Vortex.Validators;

public class CreateAccountRequestValidator : AbstractValidator<CreateAccountRequest>
{
    public CreateAccountRequestValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage("UserId is required.");
        RuleFor(x => x.Currency).IsInEnum().WithMessage("Currency must be COP, USD, or EUR.");
    }
}
