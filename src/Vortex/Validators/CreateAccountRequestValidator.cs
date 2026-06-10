using FluentValidation;
using Vortex.DTOs.Request;

namespace Vortex.Validators;

public class CreateAccountRequestValidator : AbstractValidator<CreateAccountRequest>
{
    public CreateAccountRequestValidator()
    {
        RuleFor(x => x.Currency).IsInEnum();
    }
}
