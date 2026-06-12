using FluentValidation;
using Vortex.DTOs.Request.Platform;

namespace Vortex.Validators;

public class PlatformCreateTenantRequestValidator : AbstractValidator<CreateTenantRequest>
{
    public PlatformCreateTenantRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Slug)
            .NotEmpty()
            .MaximumLength(50)
            .Matches(@"^[a-z0-9\-]+$")
            .WithMessage("Slug must contain only lowercase letters, numbers, and hyphens.");
        RuleFor(x => x.MainCurrency).NotEmpty();
        RuleFor(x => x.MaxTransactionLimit).GreaterThan(0);
        RuleFor(x => x.CommissionType)
            .NotEmpty()
            .Must(v => v == "Fixed" || v == "Percentage")
            .WithMessage("CommissionType must be 'Fixed' or 'Percentage'.");
        RuleFor(x => x.CommissionValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.AdminEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.AdminPassword).NotEmpty().MinimumLength(6);
        RuleFor(x => x.AdminFirstName).NotEmpty();
        RuleFor(x => x.AdminLastName).NotEmpty();
        RuleFor(x => x.AdminDocumentNumber).NotEmpty().WithMessage("AdminDocumentNumber is required.");
    }
}
