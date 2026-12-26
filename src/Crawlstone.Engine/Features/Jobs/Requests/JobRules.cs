using System.Text.RegularExpressions;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Jobs.Requests;

internal static partial class JobRules
{
    // Postgres takes no null character, wherever in the request it stands
    public static void EnsureStorable(string json)
    {
        if (NullCharacter().IsMatch(json))
            throw new CrawlstoneException(
                new CrawlstoneError(ErrorCode.InvalidRequest, "The request holds a null character."));
    }

    // An escaped backslash before the `u0000` makes it plain text
    [GeneratedRegex(@"(?<!\\)(\\\\)*\\u0000")]
    private static partial Regex NullCharacter();
}
