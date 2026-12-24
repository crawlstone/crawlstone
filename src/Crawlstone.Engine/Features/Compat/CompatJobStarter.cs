using System.Text.Json;
using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.Compat.Requests;
using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Requests;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>Translates both ways; the jobs are those of the native API.</summary>
internal sealed class CompatJobStarter(
    JobStarter jobs, BatchAppender batches, CompatJobMapper mapper, PublicAddress address, RequestLog log)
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
            var job = await CompatJobRefusals.Translated(
                CompatJobMapper.ScrapeOptionsField,
                () => jobs.StartCrawlAsync(crawl.Request, caller, key, cancellationToken, JobFacade.Compat));
            entry.Succeed(crawl.Warnings);

            return StartedOf(job, request, invalidUrls: null, crawl.Warnings);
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
                    () => jobs.StartBatchAsync(batch.Request, caller, key, cancellationToken, JobFacade.Compat));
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
