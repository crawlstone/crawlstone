using System.Text.RegularExpressions;

namespace Flint.Features.Jobs.Pages;

// Chrome's own name of a failure, in brackets at the end of a stored error, says nothing to a reader
internal static partial class BrowserErrorCodes
{
    public static string Without(string error) => Trailing().Replace(error, "");

    [GeneratedRegex(@"\s*\((?:net::)?ERR_[A-Z0-9_]+\)(?=\.?$)")]
    private static partial Regex Trailing();
}
