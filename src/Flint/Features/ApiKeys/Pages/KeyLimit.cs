using System.Globalization;

namespace Flint.Features.ApiKeys.Pages;

/// <summary>A limit as typed: empty for the default, or a whole number.</summary>
internal static class KeyLimit
{
    public const string NotANumber = "Enter a whole number, or leave it empty.";

    public static bool TryParse(string? text, out int? limit)
    {
        limit = null;
        if (string.IsNullOrWhiteSpace(text)) return true;

        var isNumber = int.TryParse(
            text.Trim(), NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var parsed);

        if (isNumber) limit = parsed;

        return isNumber;
    }
}
