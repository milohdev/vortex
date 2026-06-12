using FluentValidation;
using Vortex.DTOs.Request;

namespace Vortex.Validators;

public class CreateAccountRequestValidator : AbstractValidator<CreateAccountRequest>
{
    public CreateAccountRequestValidator()
    {
        RuleFor(x => x)
            .Must(x => x.UserId.HasValue || !string.IsNullOrWhiteSpace(x.DocumentNumber))
            .WithMessage("Either UserId or DocumentNumber must be provided.");

        When(x => !x.UserId.HasValue && x.DocumentNumber is not null, () =>
        {
            RuleFor(x => x.DocumentNumber)
                .MinimumLength(5).WithMessage("DocumentNumber must be at least 5 characters.")
                .MaximumLength(20).WithMessage("DocumentNumber must be at most 20 characters.")
                .Matches("^[a-zA-Z0-9]+$").WithMessage("DocumentNumber must contain only alphanumeric characters.");
        });

        RuleFor(x => x.Currency).IsInEnum().WithMessage("Currency must be COP, USD, or EUR.");
    }
}
