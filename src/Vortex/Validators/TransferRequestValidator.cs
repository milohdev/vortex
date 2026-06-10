using FluentValidation;
using Vortex.DTOs.Request;

namespace Vortex.Validators;

public class TransferRequestValidator : AbstractValidator<TransferRequest>
{
    public TransferRequestValidator()
    {
        RuleFor(x => x.SourceAccountId).NotEmpty();
        RuleFor(x => x.DestinationAccountId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x).Must(x => x.SourceAccountId != x.DestinationAccountId)
            .WithMessage("Source and destination accounts must be different.");
    }
}
