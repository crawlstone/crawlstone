using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Activity;

/// <summary>
/// Takes the tokens of <c>/files</c> links out of text.
/// </summary>
public static partial class FileTokens
{
    // Whoever knows the token of a link can open the file, so neither logs nor spans keep one
    public static string Redact(string text) =>
        text.Contains("/files/", StringComparison.OrdinalIgnoreCase)
            ? Token().Replace(text, "redacted")
            : text;

    // Longer than any name of a folder, shorter than the 43 characters of a token; within JSON it ends at the quote
    [GeneratedRegex(@"(?<=/files/)[^/?#\s""\\]{20,}", RegexOptions.IgnoreCase)]
    private static partial Regex Token();
}
