using Crawlstone.Engine.Fetch.Ladder;

namespace Crawlstone.Dashboard.Formats;

// How a page was got, said alike by the log and by a job
internal static class FetchWords
{
    public const string FromCache = "From cache";

    // The rung of a cached page is the one that got it once, not now
    public static string? Of(FetchRung? rung, bool isFromCache) =>
        isFromCache
            ? FromCache
            : rung?.Label;
}
