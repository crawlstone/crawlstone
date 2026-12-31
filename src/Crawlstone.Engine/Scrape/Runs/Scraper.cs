using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.Content;
using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Extraction.Places;
using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Files;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Scrape.Runs;

namespace Crawlstone.Engine.Scrape.Runs;

// Takes a slot for the page, then without it a place at the model, all within the request's timeout
internal sealed partial class Scraper(
    RequestLog log, ScrapeSlots slots, ScrapesInProgress running, PageSource pages, IContentReader reader,
    ResultFiles files, IPageExtractors extractors, ModelPlaces places, NetworkClock clock, ILogger<Scraper> logger)
    : IScraper
{
    private const double ShareOfModels = 0.95;

    public Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, ActionProgress progress, IScrapeSteps? steps,
        CancellationToken cancellationToken)
    {
        var target = request with
        {
            Url = TargetUrl.Complete(request.Url)
        };

        return log.RecordAsync(KindOf(request, caller), caller, async entry =>
        {
            var run = new ScrapeRun(target, caller, entry, progress, steps)
            {
                Models = new ModelFormats(await extractors.GetAsync(caller, cancellationToken))
            };

            return await ScrapeAsync(run, cancellationToken);
        });
    }

    private static RequestKind KindOf(ScrapeRequest request, Caller caller)
    {
        if (request.File is not null) return RequestKind.Parse;

        return caller.Kind is CallerKind.Job
            ? RequestKind.JobPage
            : RequestKind.Scrape;
    }

    private async Task<ScrapeResult> ScrapeAsync(ScrapeRun run, CancellationToken cancellationToken)
    {
        var start = clock.Now;
        using var span = ScrapeTelemetry.Start(run.Request.Url);

        try
        {
            var result = await PerformOnceAsync(run, cancellationToken);
            ScrapeTelemetry.Succeeded(span, result.Fetch, clock.Since(start));

            return result;
        }
        catch (Exception exception)
        {
            ScrapeTelemetry.Failed(span, exception, clock.Since(start));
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
            if (exception is not CrawlstoneException) LogUnexpected(exception.GetType().Name);

            throw run.Progress.EndWith(exception);
        }
    }

    private async Task<ScrapeResult> PerformAsync(ScrapeRun run, CancellationToken cancellationToken)
    {
        var formats = run.Request.Formats;
        Describe(run);
        ScrapeRequestRules.Check(run.Request);
        run.Models.EnsureServable(formats);
        EnsureRoom(run);

        using var deadline = new Deadline(run.Timeout, clock, cancellationToken);

        // Without the slot from here on: a model takes its time, and other pages could be fetched meanwhile
        var reading = await InTimeAsync(run, deadline, () => ReadAsync(run, deadline, cancellationToken));

        // Outside the page's time, which is mostly over when a stop ends a long wait
        var written = run.IsOfJob && run.Models.AskModel(formats)
            ? await AskForJobAsync(run, reading.Text, TimeOfModels(deadline), cancellationToken)
            : await InTimeAsync(run, deadline, () => WriteAsync(run, reading.Text, deadline));

        return Complete(run, reading.Result, written);
    }

    private static void Describe(ScrapeRun run)
    {
        var options = LoggedOptions.Of(run.Request);

        if (run.Request.File is { } file) file.Describe(run.Entry, options);
        else run.Entry.Describe(run.Request.Url, options);
    }

    private static async Task<T> InTimeAsync<T>(ScrapeRun run, Deadline deadline, Func<Task<T>> work)
    {
        try
        {
            return await work();
        }
        catch (OperationCanceledException exception) when (deadline.HasPassed)
        {
            throw new CrawlstoneException(TimedOut(run), exception);
        }
    }

    private Task<ModelOutputs> WriteAsync(ScrapeRun run, PageText text, Deadline deadline) =>
        run.Models.AskModel(run.Request.Formats)
            ? AskForCallerAsync(run, text, TimeOfModels(deadline), deadline)
            : run.Models.WriteAsync(run.Request.Formats, text, deadline.Remaining, deadline.Token);

    // Before anything is fetched, when nothing would be left without a model. A job has a bound of its own
    private void EnsureRoom(ScrapeRun run)
    {
        if (!run.IsOfJob && run.Models.AskOnlyModel(run.Request.Formats)) places.EnsureRoom(run.Models.Owner);
    }

    private async Task<PageReading> ReadAsync(
        ScrapeRun run, Deadline deadline, CancellationToken cancellationToken)
    {
        if (run.IsOfJob) return await FetchAsync(run, deadline, cancellationToken);

        using var slot = await slots.EnterAsync(deadline.Token);
        using var counted = running.Add();

        // Again, since many can have passed while this one waited for its slot
        EnsureRoom(run);

        return await FetchAsync(run, deadline, cancellationToken);
    }

    private async Task<PageReading> FetchAsync(
        ScrapeRun run, Deadline deadline, CancellationToken cancellationToken)
    {
        var start = clock.Now;
        var obtained = await GetPageAsync(run, deadline, cancellationToken);
        var duration = clock.Since(start);
        if (run.Request.File is null) run.Entry.Fetched(ScrapeResults.LoggedFetchOf(obtained));

        var needs = ScrapeResults.NeedsOf(run.Request.Formats);
        var page = obtained.Outcome.Page;

        // A crawl needs the links of the page all the same, and finds the reason among its warnings
        if (page.ScreenshotProblem is { } problem && !run.IsOfJob)
            throw new CrawlstoneException(new CrawlstoneError(ErrorCode.Unprocessable, problem));

        var options = run.Request.Content with
        {
            Documents = run.Request.Documents,
            Markdown = ScrapeResults.MarkdownOptionsOf(run.Request.Formats),
            Attributes = run.Request.Formats.OfType<AttributesFormat>().FirstOrDefault()?.Selectors ?? []
        };

        var content = await reader.ReadAsync(page, options, needs, deadline.Token);
        var isCachedInVain = run.Request.File is null && MissingText.IsIn(run.Request, obtained, content);
        if (isCachedInVain) await pages.ForgetAsync(run.Request, obtained, deadline);

        var saved = await files.SaveAsync(page, deadline.Token);
        var text = new PageText(page.FinalUrl, content.Metadata.Title, content.Markdown ?? "");
        var result = ScrapeResults.Of(run, obtained, content, duration) with
        {
            Screenshot = saved.Screenshot,
            Actions = saved.Actions
        };

        return new PageReading(result, text);
    }

    // The model gets less than all the time left, or its timeout would take the rest of the page along
    private static TimeSpan TimeOfModels(Deadline deadline) => deadline.Remaining * ShareOfModels;

    // Not by the deadline: a page that waits behind others would fail for them, after all that its fetch has cost
    private async Task<ModelOutputs> AskForJobAsync(
        ScrapeRun run, PageText text, TimeSpan within, CancellationToken cancellationToken)
    {
        var stopping = run.Steps?.Stopping ?? CancellationToken.None;

        // Given up already, and whoever did it may have begun the page anew
        cancellationToken.ThrowIfCancellationRequested();
        if (run.Steps is not null) await run.Steps.LeaveSiteAsync();

        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, stopping);
        IDisposable place;

        try
        {
            place = await places.EnterForJobAsync(run.Models.Owner, waiting.Token);
        }
        catch (OperationCanceledException) when (run.Progress.HasBegun && !cancellationToken.IsCancellationRequested)
        {
            return ModelFormats.Without(run.Request.Formats, ModelFailures.Stopped());
        }

        using (place)
        {
            run.Steps?.BeginModel();

            return await run.Models.WriteAsync(run.Request.Formats, text, within, cancellationToken);
        }
    }

    private async Task<ModelOutputs> AskForCallerAsync(
        ScrapeRun run, PageText text, TimeSpan within, Deadline deadline)
    {
        // The rest of the page is here, and one more in the line would wait in vain
        if (!run.Models.AskOnlyModel(run.Request.Formats) && places.FindRefusal(run.Models.Owner) is { } refusal)
            return ModelFormats.Without(run.Request.Formats, refusal);

        using var limit = new Deadline(within, clock, deadline.Token);

        try
        {
            using var place = await places.EnterAsync(run.Models.Owner, limit.Token);

            return await run.Models.WriteAsync(run.Request.Formats, text, limit.Remaining, deadline.Token);
        }
        catch (OperationCanceledException) when (limit.HasPassed)
        {
            return ModelFormats.Without(run.Request.Formats, ModelFailures.NoPlace());
        }
    }

    private static ScrapeResult Complete(ScrapeRun run, ScrapeResult result, ModelOutputs written)
    {
        if (written.Usage != ModelUsage.None) run.Entry.Used(written.Usage);

        // A page of a job is kept with its warning: a crawl needs its links, and a second try would cost as much again
        if (written.Failure is { } failure && !run.IsOfJob) throw failure;

        var whole = result with
        {
            Json = written.Json,
            Summary = written.Summary,
            TimedOutFormats = written.TimedOut,
            Answer = written.Answer,
            Highlights = written.Highlights,
            Warnings = [.. result.Warnings, .. written.Warnings]
        };
        run.Entry.Succeed(whole.Warnings);

        return whole;
    }

    // The fetch had only what the slot left over, but the caller knows the limit of the whole request
    private async Task<ObtainedPage> GetPageAsync(
        ScrapeRun run, Deadline deadline, CancellationToken cancellationToken)
    {
        if (run.Request.File is { } file) return await FilePages.ReadAsync(file, deadline.Token);

        try
        {
            var counts = new FetchCounts(run.Progress)
            {
                Traffic = run.Entry.Traffic,
                Owner = run.Caller.KeyId ?? Guid.Empty
            };

            return await pages.GetAsync(run.Request, counts, deadline, cancellationToken);
        }
        catch (CrawlstoneException exception) when (exception.Error.Code is ErrorCode.Timeout)
        {
            throw new CrawlstoneException(TimedOut(run), exception);
        }
    }

    private static CrawlstoneError TimedOut(ScrapeRun run) =>
        new(ErrorCode.Timeout, $"The page was not ready within {run.Timeout.TotalSeconds:0.#} seconds.");

    [LoggerMessage(Level = LogLevel.Error, Message = "A scrape failed with {Exception} after its actions had begun")]
    private partial void LogUnexpected(string exception);
}
