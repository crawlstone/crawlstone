using FluentValidation;

namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>The rules several features have for their settings, with the key in the message.</summary>
public static class SettingRules
{
    public static IRuleBuilderOptions<TOptions, TValue> Between<TOptions, TValue>(
        this IRuleBuilder<TOptions, TValue> rule, TValue minimum, TValue maximum)
        where TValue : IComparable<TValue>, IComparable =>
        rule
            .InclusiveBetween(minimum, maximum)
            .WithMessage("{PropertyName} must be between {From} and {To}.");

    // What can't stand in a header is no key; the message never quotes the value
    public static IRuleBuilderOptions<TOptions, string> HeaderKey<TOptions>(this IRuleBuilder<TOptions, string> rule) =>
        rule
            .Matches(@"^\s*[\x21-\x7E]*\s*\z")
            .WithMessage("{PropertyName} takes no spaces or special characters.");
}
