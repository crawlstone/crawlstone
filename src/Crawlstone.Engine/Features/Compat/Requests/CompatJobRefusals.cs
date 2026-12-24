using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>Refusals of a job, whose fields have other names in Firecrawl's requests.</summary>
internal static class CompatJobRefusals
{
    private const string Scrape = "scrape.";

    private static readonly Dictionary<string, string> Names =
        new(StringComparer.Ordinal)
        {
            ["id"] = "appendToId",
            ["maxDepth"] = "maxDiscoveryDepth",
            ["concurrency"] = "maxConcurrency"
        };

    public static CrawlstoneException OfDelay(Exception? inner = null) =>
        CompatRefusals.Of("delay", "The delay must be between 0 and 600 seconds.", inner);

    /// <summary>Runs a start; `scrapeOptions` is where the request holds those, or null at its top.</summary>
    public static async Task<T> Translated<T>(string? scrapeOptions, Func<Task<T>> start)
    {
        try
        {
            return await start();
        }
        catch (CrawlstoneException refusal) when (refusal.Error.Details is { } details)
        {
            // The job counts in milliseconds
            if (details.ContainsKey("delayMs")) throw OfDelay(refusal);

            var named = refusal.Error with
            {
                Details = details.ToDictionary(field => NameOf(field.Key, scrapeOptions), field => field.Value)
            };

            throw new CrawlstoneException(named, refusal);
        }
    }

    private static string NameOf(string field, string? scrapeOptions)
    {
        if (!field.StartsWith(Scrape, StringComparison.Ordinal)) return Names.GetValueOrDefault(field, field);

        var option = CompatRefusals.NameOf(field[Scrape.Length..]);

        return scrapeOptions is null
            ? option
            : $"{scrapeOptions}.{option}";
    }
}
