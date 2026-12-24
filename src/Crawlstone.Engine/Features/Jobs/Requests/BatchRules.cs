namespace Crawlstone.Engine.Features.Jobs.Requests;

/// <summary>What a batch may ask for, apart from its addresses; the refusal names the field.</summary>
internal static class BatchRules
{
    public const int MaxUrls = 10_000;

    public static void Check(BatchRequest request)
    {
        CheckCount(request.Urls);
        JobRules.Check(request.Concurrency, request.Webhook, request.Scrape);
    }

    public static void CheckCount(IReadOnlyList<string> urls)
    {
        if (urls.Count is 0 or > MaxUrls) throw JobRefusals.Of("urls", $"A batch takes 1 to {MaxUrls} URLs.");
    }
}
