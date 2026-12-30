using System.Text.Json;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Extraction.Places;
using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Crawls;

namespace Crawlstone.Engine.Firecrawl.Jobs;

// Has the language model turn the `prompt` of a crawl into options
internal sealed class CrawlPlanner(IPageExtractors models, ModelPlaces places, NetworkClock clock)
{
    private const string Field = "prompt";

    private const int MaxLength = 10_000;

    // Somebody waits for the answer to the start
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    private const string Instructions =
        """
        You turn a wish for the crawl of a website into the options of the crawler, and answer with one JSON object,
        without any other text. The user message has the address the crawl starts at.
        Set an option only when the wish asks for it, and use null for every other one.
        - includePaths: regular expressions of which the path of a page must match one, such as "/blog/.*".
          Write one for each part of the site, without ^ and $, and without look-around.
        - excludePaths: the same for pages to leave out.
        - maxDiscoveryDepth: how many links away from the start a page may be.
        - limit: the most pages.
        - crawlEntireDomain: true when the wish needs pages that are not below the path of the start address.
        - allowSubdomains, allowExternalLinks: true only when the wish names subdomains or other sites.
        - sitemap: "skip" without the sitemap, "only" for nothing but the pages in it.
        - ignoreQueryParameters: true when pages that differ only in their query are the same.
        """;

    // Every property is required, or a provider with strict schemas refuses it
    private static readonly JsonElement Schema = JsonElement.Parse(
        """
        {
          "type": "object",
          "properties": {
            "includePaths": { "type": ["array", "null"], "items": { "type": "string" } },
            "excludePaths": { "type": ["array", "null"], "items": { "type": "string" } },
            "maxDiscoveryDepth": { "type": ["integer", "null"], "minimum": 0, "maximum": 1000 },
            "limit": { "type": ["integer", "null"], "minimum": 1, "maximum": 10000 },
            "crawlEntireDomain": { "type": ["boolean", "null"] },
            "allowSubdomains": { "type": ["boolean", "null"] },
            "allowExternalLinks": { "type": ["boolean", "null"] },
            "sitemap": { "type": ["string", "null"], "enum": ["include", "skip", "only", null] },
            "ignoreQueryParameters": { "type": ["boolean", "null"] }
          },
          "required": [
            "includePaths", "excludePaths", "maxDiscoveryDepth", "limit", "crawlEntireDomain", "allowSubdomains",
            "allowExternalLinks", "sitemap", "ignoreQueryParameters"
          ],
          "additionalProperties": false
        }
        """);

    public static bool IsAsked(CompatCrawlRequest sent) => !string.IsNullOrWhiteSpace(sent.Prompt);

    public async Task<CrawlPlan> PlanAsync(
        CompatCrawlRequest sent, Caller caller, RequestEntry entry, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sent.Prompt)) throw CompatRefusals.Of(Field, $"`{Field}` is required.");
        if (sent.Prompt.Length > MaxLength)
            throw CompatRefusals.Of(Field, $"`{Field}` can have up to {MaxLength} characters.");

        var model = await models.GetAsync(caller, cancellationToken);
        if (!model.IsConfigured) throw NoModel();

        var url = CompatUrls.Of(sent.Url);
        var page = new PageText(url, Title: null, "The crawl starts at this address.");
        var query = new JsonQuery(Schema, sent.Prompt)
        {
            Task = Instructions
        };

        var answer = await AskAsync(
            within => model.ExtractAsync(page, query, within, cancellationToken), model.Owner, entry,
            cancellationToken);
        var generated = answer
            .EnumerateObject()
            .Where(option => option.Value.ValueKind is not JsonValueKind.Null)
            .ToDictionary(option => option.Name, option => option.Value);
        var options = CompatJson.Read<CompatCrawlRequest>(answer, Field);
        EnsureUsable(options);

        return new CrawlPlan(generated, Merged(sent, options));
    }

    private async Task<JsonElement> AskAsync(
        Func<TimeSpan, Task<JsonExtraction>> ask, string? owner, RequestEntry entry,
        CancellationToken cancellationToken)
    {
        places.EnsureRoom(owner);
        using var deadline = new Deadline(Limit, clock, cancellationToken);

        try
        {
            using var place = await places.EnterAsync(owner, deadline.Token);
            var extraction = await ask(deadline.Remaining);
            entry.Used(extraction.Usage);

            return extraction.Value;
        }
        catch (ExtractionException failure)
        {
            entry.Used(failure.Usage);
            throw;
        }
        catch (OperationCanceledException) when (deadline.HasPassed)
        {
            throw ModelFailures.NoPlace();
        }
    }

    // Without a broken pattern the crawl would take more than was asked for
    private static void EnsureUsable(CompatCrawlRequest options)
    {
        string[] patterns = [.. options.IncludePaths ?? [], .. options.ExcludePaths ?? []];

        if (patterns.Length > PathPatterns.MostPatterns || patterns.Any(IsBroken)) throw Unusable();
    }

    private static bool IsBroken(string pattern) => CompatPatterns.ProblemOf(pattern) is not null;

    private static CompatCrawlRequest Merged(CompatCrawlRequest sent, CompatCrawlRequest generated) =>
        sent with
        {
            IncludePaths = sent.IncludePaths ?? generated.IncludePaths,
            ExcludePaths = sent.ExcludePaths ?? generated.ExcludePaths,
            MaxDiscoveryDepth = sent.MaxDiscoveryDepth ?? generated.MaxDiscoveryDepth,
            Limit = sent.Limit ?? generated.Limit,
            CrawlEntireDomain = sent.CrawlEntireDomain ?? generated.CrawlEntireDomain,
            AllowSubdomains = sent.AllowSubdomains ?? generated.AllowSubdomains,
            AllowExternalLinks = sent.AllowExternalLinks ?? generated.AllowExternalLinks,
            Sitemap = sent.Sitemap ?? generated.Sitemap,
            IgnoreQueryParameters = sent.IgnoreQueryParameters ?? generated.IgnoreQueryParameters
        };

    // Not ignored, or the crawl would take the whole site
    private static CrawlstoneException NoModel() =>
        new(new CrawlstoneError(
            ErrorCode.LlmUnavailable,
            $"`{Field}` needs a language model, and none is set up. An administrator can add one in the dashboard. "
            + "Without one, leave it out and set options such as `includePaths`.")
        {
            NotConfigured = true
        });

    private static CrawlstoneException Unusable() =>
        new(new CrawlstoneError(
            ErrorCode.Unprocessable,
            $"The language model made path patterns of `{Field}` that can't be used. Set `includePaths` yourself, or "
            + "write the prompt in other words."));
}
