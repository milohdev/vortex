using FluentValidation;
using Vortex.DTOs.Request;

namespace Vortex.Validators;

public class UpdateTenantConfigRequestValidator : AbstractValidator<UpdateTenantConfigRequest>
{
    public UpdateTenantConfigRequestValidator()
    {
        RuleFor(x => x.CommissionType)
            .Must(v => v == "Fixed" || v == "Percentage")
            .WithMessage("CommissionType must be 'Fixed' or 'Percentage'.")
            .When(x => x.CommissionType != null);

        RuleFor(x => x.CommissionValue)
            .GreaterThanOrEqualTo(0)
            .When(x => x.CommissionValue.HasValue);

        RuleFor(x => x.MaxTransactionLimit)
            .GreaterThan(0)
            .When(x => x.MaxTransactionLimit.HasValue);

        RuleFor(x => x.WebhookUrl)
            .Must(url => string.IsNullOrEmpty(url) || Uri.TryCreate(url, UriKind.Absolute, out _))
            .WithMessage("WebhookUrl must be a valid absolute URL or an empty string.")
            .When(x => x.WebhookUrl != null);

        RuleForEach(x => x.ExchangeRates)
            .ChildRules(r =>
            {
                r.RuleFor(e => e.From).NotEmpty();
                r.RuleFor(e => e.To).NotEmpty();
                r.RuleFor(e => e.Rate).GreaterThan(0);
            })
            .When(x => x.ExchangeRates != null);
    }
}
