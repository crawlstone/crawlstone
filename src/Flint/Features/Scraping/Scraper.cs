using Flint.Features.Activity;
using Flint.Features.ApiKeys;
using Flint.Features.Content;
using Flint.Features.Extraction;
using Flint.Features.Fetching;
using Flint.Features.Scraping.Caching;
using Flint.Features.Scraping.Requests;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Scraping;

/// <summary>From a request to its result: a slot, the page, its content, all within the request's timeout.</summary>
internal sealed partial class Scraper(
    RequestLog log, ScrapeSlots slots, ScrapesInProgress running, PageSource pages, IContentReader reader,
    ResultFiles files, ModelFormats models, NetworkClock clock, ILogger<Scraper> logger)
    : IScraper
{
    private const double ShareOfModels = 0.95;

    public Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, ActionProgress progress, CancellationToken cancellationToken)
    {
        var kind = caller.Kind is CallerKind.Job
            ? RequestKind.JobPage
            : RequestKind.Scrape;

        var target = request with
        {
            Url = TargetUrl.Complete(request.Url)
        };

        return log.RecordAsync(
            kind, caller, entry => ScrapeAsync(new ScrapeRun(target, caller, entry, progress), cancellationToken));
    }

    private async Task<ScrapeResult> ScrapeAsync(ScrapeRun run, CancellationToken cancellationToken)
    {
        var start = clock.Now;
        using var span = ScrapingTelemetry.Start(run.Request.Url);

        try
        {
            var result = await PerformOnceAsync(run, cancellationToken);
            ScrapingTelemetry.Succeeded(span, result.Fetch, clock.Since(start));

            return result;
        }
        catch (Exception exception)
        {
            ScrapingTelemetry.Failed(span, exception, clock.Since(start));
            throw;
        }
    }

    // Not a word of a failure may move a client to send a form a second time
    private async Task<ScrapeResult> PerformOnceAsync(ScrapeRun run, CancellationToken cancellationToken)
    {
        try
        {
            return await PerformAsync(run, cancellationToken);
        }
        catch (Exception exception) when (run.Progress.HasBegun && !cancellationToken.IsCancellationRequested)
        {
            if (exception is not FlintException) LogUnexpected(exception.GetType().Name);

            throw run.Progress.EndWith(exception);
        }
    }

    private async Task<ScrapeResult> PerformAsync(ScrapeRun run, CancellationToken cancellationToken)
    {
        run.Entry.Describe(run.Request.Url, LoggedOptions.Of(run.Request));
        ScrapeRequestRules.Check(run.Request);
        models.EnsureServable(run.Request.Formats);

        using var deadline = new Deadline(run.Timeout, clock, cancellationToken);

        try
        {
            using var slot = await EnterAsync(run.Caller, deadline.Token);
            using var counted = slot is null ? null : running.Add();

            return await ReadAsync(run, deadline);
        }
        catch (OperationCanceledException exception) when (deadline.HasPassed)
        {
            throw new FlintException(TimedOut(run), exception);
        }
    }

    // A job has a limit of its own, and nobody waits for its answer
    private async Task<IDisposable?> EnterAsync(Caller caller, CancellationToken cancellationToken) =>
        caller.Kind is CallerKind.Job
            ? null
            : await slots.EnterAsync(cancellationToken);

    private async Task<ScrapeResult> ReadAsync(ScrapeRun run, Deadline deadline)
    {
        var start = clock.Now;
        var obtained = await GetPageAsync(run, deadline);
        var duration = clock.Since(start);
        run.Entry.Fetched(ScrapeResults.LoggedFetchOf(obtained));

        var needs = ScrapeResults.NeedsOf(run.Request.Formats);
        var page = obtained.Outcome.Page;

        var options = run.Request.Content with
        {
            Documents = run.Request.Documents
        };

        var content = await reader.ReadAsync(page, options, needs, deadline.Token);
        if (MissingText.IsIn(run.Request, obtained, content)) await pages.ForgetAsync(run.Request, obtained, deadline);

        var saved = await files.SaveAsync(page, deadline.Token);
        var written = await WriteAsync(run, page, content, deadline);
        var result = ScrapeResults.Of(run, obtained, content, duration);
        var whole = result with
        {
            Json = written.Json,
            Summary = written.Summary,
            Screenshot = saved.Screenshot,
            Actions = saved.Actions,
            Warnings = [.. result.Warnings, .. written.Warnings]
        };
        run.Entry.Succeed(whole.Warnings);

        return whole;
    }

    // The model gets less than all the time left, or its timeout would take the rest of the page along
    private async Task<ModelOutputs> WriteAsync(
        ScrapeRun run, FetchedPage page, PageContent content, Deadline deadline)
    {
        var text = new PageText(page.FinalUrl, content.Metadata.Title, content.Markdown ?? "");
        var within = deadline.Remaining * ShareOfModels;
        var written = await models.WriteAsync(run.Request.Formats, text, within, deadline.Token);
        if (written.Usage != ModelUsage.None) run.Entry.Used(written.Usage);

        // A page of a job is kept with its warning: a crawl needs its links, and a second try would cost as much again
        return written.Failure is { } failure && run.Caller.Kind is not CallerKind.Job
            ? throw failure
            : written;
    }

    // The fetch had only what the slot left over, but the caller knows the limit of the whole request
    private async Task<ObtainedPage> GetPageAsync(ScrapeRun run, Deadline deadline)
    {
        try
        {
            return await pages.GetAsync(run.Request, run.Progress, deadline);
        }
        catch (FlintException exception) when (exception.Error.Code is ErrorCode.Timeout)
        {
            throw new FlintException(TimedOut(run), exception);
        }
    }

    private static FlintError TimedOut(ScrapeRun run) =>
        new(ErrorCode.Timeout, $"The page was not ready within {run.Timeout.TotalSeconds:0.#} seconds.");

    [LoggerMessage(Level = LogLevel.Error, Message = "A scrape failed with {Exception} after its actions had begun")]
    private partial void LogUnexpected(string exception);
}
