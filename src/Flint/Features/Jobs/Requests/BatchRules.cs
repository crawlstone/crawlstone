namespace Flint.Features.Jobs.Requests;

/// <summary>What a batch may ask for, apart from its addresses; the refusal names the field.</summary>
internal static class BatchRules
{
    private const int MaxUrls = 10_000;

    public static void Check(BatchRequest request)
    {
        if (request.Urls.Count is 0 or > MaxUrls) throw JobRefusals.Of("urls", $"A batch takes 1 to {MaxUrls} URLs.");

        JobRules.Check(request.Concurrency, request.Webhook, request.Scrape);
    }
}
