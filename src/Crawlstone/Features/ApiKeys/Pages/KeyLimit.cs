using System.Globalization;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.ApiKeys;

namespace Crawlstone.Features.ApiKeys.Pages;

/// <summary>A limit as typed: empty for the default, or a whole number, grouped or not.</summary>
internal static class KeyLimit
{
    public const string NotANumber = "Enter a whole number, or leave it empty.";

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

    // A parser takes a separator anywhere, and `1,5` for 15
    private static string Grouped(int number) => number.ToString("N0", CultureInfo.CurrentCulture);
}
