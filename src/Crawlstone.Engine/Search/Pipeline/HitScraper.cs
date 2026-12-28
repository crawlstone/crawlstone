using System.Collections.Concurrent;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Results;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Search.Pipeline;

// Scrapes the web and news hits of a search within its deadline; no hit fails the search
internal sealed class HitScraper(IScraper scraper, IOptionsMonitor<SearchOptions> options, ILogger<HitScraper> logger)
{
    // What the answer needs after the last scrape, and the shortest timeout a scrape takes
    private static readonly TimeSpan Margin = TimeSpan.FromMilliseconds(500);

    private static readonly TimeSpan Shortest = TimeSpan.FromSeconds(1);

    public async Task<SearchResult> ScrapeAsync(
        SearchResult result, ScrapeOptions scrape, Caller caller, Deadline deadline)
    {
        var web = result.Web.Select(hit => (hit.Position, hit.Url));
        var news = result.News.Select(hit => (hit.Position, hit.Url));
        var addresses = web
            .Concat(news)
            .OrderBy(hit => hit.Position)
            .Select(hit => hit.Url)
            .Distinct()
            .ToList();

        var scraped = await ScrapeAllAsync(addresses, scrape, caller, deadline);
        var warnings = WarningsOf(addresses, scraped);

        return result with
        {
            Web = [.. result.Web.Select(hit => hit with { Page = scraped.Pages.GetValueOrDefault(hit.Url) })],
            News = [.. result.News.Select(hit => hit with { Page = scraped.Pages.GetValueOrDefault(hit.Url) })],
            Warnings = [.. result.Warnings, .. warnings]
        };
    }

    // In the order of the list, so the best hits are scraped when there is time for some only
    private async Task<ScrapedHits> ScrapeAllAsync(
        IReadOnlyList<string> addresses, ScrapeOptions scrape, Caller caller, Deadline deadline)
    {
        var scraped = new ScrapedHits();
        var job = new Job(scrape, caller, deadline, scraped);
        var parallel = new ParallelOptions
        {
            MaxDegreeOfParallelism = options.CurrentValue.ScrapeConcurrency
        };

        await Parallel.ForEachAsync(addresses, parallel, async (address, _) =>
            await ScrapeAsync(address, job));

        return scraped;
    }

    private async Task ScrapeAsync(string address, Job job)
    {
        var (scrape, caller, deadline, scraped) = job;
        var left = deadline.Remaining - Margin;
        if (left < Shortest || deadline.HasPassed) return;

        var timeout = (int)Math.Min(scrape.Request.TimeoutMs, left.TotalMilliseconds);
        var transport = scrape.Request with
        {
            TimeoutMs = timeout
        };

        var request = scrape.For(new Uri(address)) with
        {
            Request = transport
        };

        try
        {
            scraped.Pages[address] = await scraper.ScrapeAsync(request, caller, deadline.Token);
        }
        catch (CrawlstoneException exception)
        {
            // A scrape cut short by the search's time counts with those that never started
            var isCutShort = exception.Error.Code is ErrorCode.Timeout && timeout < scrape.Request.TimeoutMs;
            if (!isCutShort) scraped.Failures[address] = exception.Error.Message;
        }
        catch (OperationCanceledException) when (deadline.HasPassed)
        {
        }
        // Only the caller's leaving ends every scrape; a cancellation inside one is that hit's failure
        catch (Exception exception) when (
            exception is not OperationCanceledException || !deadline.Token.IsCancellationRequested)
        {
            logger.LogError("The scrape of a search hit failed with {Exception}", exception.GetType().Name);
            scraped.Failures[address] = "It failed unexpectedly.";
        }
    }

    // A query can hold a token, and warnings are logged
    private static IEnumerable<string> WarningsOf(IReadOnlyList<string> addresses, ScrapedHits scraped)
    {
        var failures = addresses
            .Where(scraped.Failures.ContainsKey)
            .Select(address =>
                $"Could not scrape {new Uri(address).GetLeftPart(UriPartial.Path)}: {scraped.Failures[address]}")
            .ToList();

        var late = addresses.Count - scraped.Pages.Count - failures.Count;
        if (late == 0) return failures;

        return [.. failures, $"{late} of {addresses.Count} hits were not scraped: the search ran out of time."];
    }

    // What every hit of one search shares
    private sealed record Job(ScrapeOptions Options, Caller Caller, Deadline Deadline, ScrapedHits Scraped);

    private sealed class ScrapedHits
    {
        public ConcurrentDictionary<string, ScrapeResult> Pages { get; } = new(StringComparer.Ordinal);

        public ConcurrentDictionary<string, string> Failures { get; } = new(StringComparer.Ordinal);
    }
}
