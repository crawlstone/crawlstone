namespace Crawlstone.Engine.Firecrawl.Requests;

// The `timeout` of a map or a search, which Firecrawl doesn't bound
internal static class CompatTimeouts
{
    // The longest both take
    private const int MaxMs = 300_000;

    public static int? Of(int? sent, List<string> warnings)
    {
        if (sent is not > MaxMs) return sent;

        warnings.Add($"The `timeout` was cut to {MaxMs} milliseconds, the longest Crawlstone takes.");
        return MaxMs;
    }
}
