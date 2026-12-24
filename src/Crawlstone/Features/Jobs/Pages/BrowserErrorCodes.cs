using System.Text.RegularExpressions;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Jobs;

namespace Crawlstone.Features.Jobs.Pages;

// Chrome's own name of a failure, in brackets at the end of a stored error, says nothing to a reader
internal static partial class BrowserErrorCodes
{
    public static string Without(string error)
    {
        var sentence = Trailing().Replace(error, "");
        return sentence == error || sentence.EndsWith('.')
            ? sentence
            : $"{sentence}.";
    }

    [GeneratedRegex(@"\s*\((?:net::)?ERR_[A-Z0-9_]+\)(?=\.?$)")]
    private static partial Regex Trailing();
}
