using Crawlstone.Security.Accounts;
using FluentValidation;

namespace Crawlstone.Security.Forms;

// What the first page of a new Crawlstone asks
internal sealed class SetupForm
{
    public string? Name { get; set; }

    public string? Password { get; set; }

    public string? Repeated { get; set; }
}

internal sealed class SetupFormValidator : AbstractValidator<SetupForm>
{
    public SetupFormValidator()
    {
        RuleFor(form => form.Name).AccountName();
        RuleFor(form => form.Password).NewPassword();
        RuleFor(form => form.Repeated)
            .Equal(form => form.Password)
            .WithMessage("The passwords differ.");
    }
}
