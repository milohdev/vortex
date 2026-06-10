using FluentValidation;
using Vortex.DTOs.Request;

namespace Vortex.Validators;

public class CreateTenantRequestValidator : AbstractValidator<CreateTenantRequest>
{
    public CreateTenantRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Slug).NotEmpty().MaximumLength(50).Matches("^[a-z0-9-]+$");
        RuleFor(x => x.ConnectionString).NotEmpty();
    }
}
