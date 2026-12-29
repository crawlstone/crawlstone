using Crawlstone.Accounts.Forms;
using FluentValidation;

namespace Crawlstone.Accounts.Options;

public sealed class FirstAdminOptionsValidator : AbstractValidator<FirstAdminOptions>
{
    private const string UsernameSetting = $"{FirstAdminOptions.Section}:{nameof(FirstAdminOptions.Username)}";

    private const string PasswordSetting = $"{FirstAdminOptions.Section}:{nameof(FirstAdminOptions.Password)}";

    public FirstAdminOptionsValidator()
    {
        RuleFor(options => options.Username)
            .Must(name => !string.IsNullOrWhiteSpace(name) && name.Length <= AccountRules.MaxNameLength)
            .WithMessage($"{UsernameSetting} must have 1 to {AccountRules.MaxNameLength} characters");

        RuleFor(options => options.Password)
            .Length(AccountRules.MinPasswordLength, AccountRules.MaxPasswordLength)
            .When(options => options.Password.Length > 0)
            .WithMessage($"{PasswordSetting} must have {AccountRules.MinPasswordLength} to "
                + $"{AccountRules.MaxPasswordLength} characters");
    }
}
