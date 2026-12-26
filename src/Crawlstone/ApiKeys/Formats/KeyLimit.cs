using System.Globalization;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.ApiKeys;
using FluentValidation;

namespace Crawlstone.ApiKeys.Formats;

/// <summary>A limit as typed: empty for the default, or a whole number, grouped or not.</summary>
internal static class KeyLimit
{
    private const string NotANumber = "Enter a whole number, or leave it empty.";

    public static bool TryParse(string? text, out int? limit)
    {
        limit = null;
        if (string.IsNullOrWhiteSpace(text)) return true;

        var typed = text.Trim();
        var isNumber = int.TryParse(typed, NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var parsed)
            && (typed.All(char.IsAsciiDigit) || typed == Grouped(parsed));

        if (isNumber) limit = parsed;

        return isNumber;
    }

    /// <summary>The limit of a text that was validated.</summary>
    public static int? Parse(string? text) =>
        TryParse(text, out var limit)
            ? limit
            : throw new FormatException(NotANumber);

    public static IRuleBuilderOptions<T, string?> TypedKeyLimit<T>(this IRuleBuilder<T, string?> rule) =>
        rule
            .Must(text => TryParse(text, out _))
            .WithMessage(NotANumber);

    // A parser takes a separator anywhere, and `1,5` for 15
    private static string Grouped(int number) => number.ToString("N0", CultureInfo.CurrentCulture);
}
