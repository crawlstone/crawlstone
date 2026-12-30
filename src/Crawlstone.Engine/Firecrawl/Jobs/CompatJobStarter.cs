using System.Text.Json;
using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Endpoints;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Firecrawl.Jobs;

// Translates both ways; the jobs are those of the native API
internal sealed class CompatJobStarter(
    JobStarter jobs, BatchAppender batches, CompatJobMapper mapper, CrawlPlanner planner, PublicAddress address,
    RequestLog log)
    : ICompatJobStarter
{
    private const string NoOptions = "{}";

    // The SDK sends a start again after an answer it lost, without saying so
    private static readonly TimeSpan RepeatWindow = TimeSpan.FromSeconds(10);

    public async Task<CompatJobStarted> StartCrawlAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken)
    {
        var sent = await CompatJson.ReadBodyAsync<CompatCrawlRequest>(request, cancellationToken);

        return await log.RecordAsync(RequestKind.Crawl, caller, async entry =>
        {
            // The starter describes it whole, but never sees one that is refused before
            entry.Describe(CompatUrls.Of(sent.Url), NoOptions);
            var crawl = await mapper.MapAsync(sent, cancellationToken);
            var key = KeyOf(request, sent with { Others = WithoutOrigin(sent.Others) });
            var isPlanned = CrawlPlanner.IsAsked(sent);

            // The model costs, so nobody asks it for a crawl that is refused anyway or runs already
            var job = isPlanned
                ? await CompatJobRefusals.Translated(
                    CompatJobMapper.ScrapeOptionsField,
                    () => jobs.CheckCrawlAsync(crawl.Request, caller, key, cancellationToken))
                : null;
            CrawlPlan? plan = null;

            if (job is null)
            {
                if (isPlanned)
                {
                    plan = await planner.PlanAsync(sent, caller, entry, cancellationToken);
                    crawl = await mapper.MapAsync(plan.Request, cancellationToken);
                }

                job = await CompatJobRefusals.Translated(
                    CompatJobMapper.ScrapeOptionsField,
                    () => jobs.StartCrawlAsync(
                        crawl.Request, caller, key, OriginOf(crawl.Warnings), cancellationToken));
            }

            entry.Succeed(crawl.Warnings);
            var started = StartedOf(job, request, invalidUrls: null, crawl.Warnings);

            return isPlanned
                ? WithOptions(started, job, crawl.Request, plan)
                : started;
        });
    }

    // An earlier start's crawl has the options of its own plan, which nobody kept apart from the others
    private static CompatJobStarted WithOptions(
        CompatJobStarted started, JobReference job, CrawlRequest crawl, CrawlPlan? plan) =>
        job.EarlierRequest is { } earlier
            ? started with { FinalCrawlerOptions = CompatCrawlOptions.Of(earlier) }
            : started with
            {
                PromptGeneratedOptions = plan?.Generated,
                FinalCrawlerOptions = CompatCrawlOptions.Of(crawl)
            };

    public async Task<CompatParamsPreview> PreviewAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken)
    {
        var sent = await CompatJson.ReadBodyAsync<CompatCrawlRequest>(request, cancellationToken);

        return await log.RecordAsync(RequestKind.Crawl, caller, async entry =>
        {
            var url = CompatUrls.Of(sent.Url);
            entry.Describe(url, NoOptions);
            await jobs.AskGatesAsync(caller, cancellationToken);
            var plan = await planner.PlanAsync(sent, caller, entry, cancellationToken);
            entry.Succeed([]);

            return new CompatParamsPreview(new Dictionary<string, JsonElement>(plan.Generated)
            {
                ["url"] = JsonSerializer.SerializeToElement(url.OriginalString)
            });
        });
    }

    public async Task<CompatJobStarted> StartBatchAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken)
    {
        var sent = await CompatJson.ReadBodyAsync<CompatBatchRequest>(request, cancellationToken);

        return await log.RecordAsync(RequestKind.Batch, caller, async entry =>
        {
            var batch = await mapper.MapAsync(sent, cancellationToken);
            var key = KeyOf(request, sent with { Others = WithoutOrigin(sent.Others) });
            var job = batch.AppendTo is { } running
                ? await AppendAsync(running, batch.Request, caller, cancellationToken)
                : await CompatJobRefusals.Translated(
                    scrapeOptions: null,
                    () => jobs.StartBatchAsync(
                        batch.Request, caller, key, OriginOf(batch.Warnings), cancellationToken));
            entry.Succeed(batch.Warnings);

            var invalidUrls = batch.Request.IgnoreInvalidUrls
                ? job.InvalidUrls
                : null;

            return StartedOf(job, request, invalidUrls, batch.Warnings);
        });
    }

    private Task<JobReference> AppendAsync(
        Guid id, BatchRequest batch, Caller caller, CancellationToken cancellationToken) =>
        CompatJobRefusals.Translated(
            scrapeOptions: null,
            () => batches.AppendAsync(id, batch.Urls, batch.IgnoreInvalidUrls, caller, cancellationToken));

    private static JobOrigin OriginOf(IReadOnlyList<string> warnings) => new(JobFacade.Compat, warnings);

    // Of what was sent: the mapped request depends on which proxies work at the moment
    private static JobStartKey KeyOf<TSent>(HttpRequest request, TSent sent)
    {
        var hash = JobStartKey.BodyHashOf(sent);
        var header = JobStartKey.FromHeader(request.Headers[PostBatchEndpoint.KeyHeader].ToString());
        var guess = new JobStartKey($"body {hash}", RepeatWindow)
        {
            IsGuess = true
        };

        return (header ?? guess) with
        {
            BodyHash = hash
        };
    }

    // The name and release of the client, which changes nothing
    private static Dictionary<string, JsonElement> WithoutOrigin(Dictionary<string, JsonElement> others) =>
        others
            .Where(option => option.Key != "origin")
            .ToDictionary(option => option.Key, option => option.Value);

    private CompatJobStarted StartedOf(
        JobReference job, HttpRequest request, IReadOnlyList<string>? invalidUrls, IReadOnlyList<string> warnings) =>
        new(
            Id: job.Id,
            Url: address.For(request) + CompatJobRoutes.UrlOf(job.Kind, job.Id),
            InvalidURLs: invalidUrls,
            Warning: warnings is [] ? null : string.Join(" ", warnings)
        );
}
