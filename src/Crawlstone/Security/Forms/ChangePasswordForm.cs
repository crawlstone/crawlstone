using Crawlstone.Security.Accounts;
using FluentValidation;

namespace Crawlstone.Security.Forms;

internal sealed class ChangePasswordForm
{
    public string? Current { get; set; }

    public string? Password { get; set; }

    public string? Repeated { get; set; }
}

internal sealed class ChangePasswordFormValidator : AbstractValidator<ChangePasswordForm>
{
    public ChangePasswordFormValidator()
    {
        RuleFor(form => form.Current)
            .NotEmpty()
            .WithMessage("Enter your current password.");
        RuleFor(form => form.Password).NewPassword();
        RuleFor(form => form.Repeated)
            .Equal(form => form.Password)
            .WithMessage("The passwords differ.");
    }
}
