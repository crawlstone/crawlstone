using FluentValidation;

namespace Crawlstone.Security.Accounts;

/// <summary>
/// What a username and a password have to be, for every form that asks for one.
/// </summary>
public static class AccountRules
{
    public const int MaxNameLength = 100;

    public const int MinPasswordLength = 12;

    // Hashing takes longer with the length, and anybody may send one
    public const int MaxPasswordLength = 200;

    public static void AccountName<T>(this IRuleBuilderInitial<T, string?> rule) =>
        rule
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Enter a username.")
            .MaximumLength(MaxNameLength)
            .WithMessage($"Use at most {MaxNameLength} characters.");

    public static void NewPassword<T>(this IRuleBuilderInitial<T, string?> rule) =>
        rule
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Enter a password.")
            .MinimumLength(MinPasswordLength)
            .WithMessage($"Use at least {MinPasswordLength} characters.")
            .MaximumLength(MaxPasswordLength)
            .WithMessage($"Use at most {MaxPasswordLength} characters.");
}
