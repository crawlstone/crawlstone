using FluentValidation;

namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// The rules several features have for their settings, with the key in the message.
/// </summary>
public static class SettingRules
{
    /// <summary>
    /// Requires a value between the two, both included.
    /// </summary>
    public static IRuleBuilderOptions<TOptions, TValue> Between<TOptions, TValue>(
        this IRuleBuilder<TOptions, TValue> rule, TValue minimum, TValue maximum)
        where TValue : IComparable<TValue>, IComparable =>
        rule
            .InclusiveBetween(minimum, maximum)
            .WithMessage("{PropertyName} must be between {From} and {To}.");

    /// <summary>
    /// Requires a key that can stand in an HTTP header; the message never quotes the value.
    /// </summary>
    public static IRuleBuilderOptions<TOptions, string> HeaderKey<TOptions>(this IRuleBuilder<TOptions, string> rule) =>
        rule
            .Matches(@"^\s*[\x21-\x7E]*\s*\z")
            .WithMessage("{PropertyName} takes no spaces or special characters.");
}
