using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Views;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Marten;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Jobs.Views;

public sealed class JobDetail(
    IDocumentStore store, JobReader reader, JobCanceller canceller, JobStarter starter, JobRequests requests,
    IOptionsMonitor<JobsOptions> options, TimeProvider time) : IJobDetail
{
    /// <summary>
    /// The most characters of one format, or of all links together, that are sent to the browser.
    /// </summary>
    public const int MostCharacters = 100_000;

    internal const int MostLinks = 500;

    // Longer ones are no address anybody opens, and a site can fill a sheet with them
    private const int MostOfAddress = 2_000;

    private const int MostOfTitle = 500;

    internal const int MostDeliveries = 100;

    private const string NoSuchJob = "This job no longer exists.";

    private const string RequestLost = "The request of this job can't be read anymore, so it can't run again.";

    private const string PagesDeleted =
        "The addresses of this batch were deleted with its pages, so it can't run again. Send the batch again.";

    public async Task<JobDetails?> ReadAsync(Guid jobId, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var job = await session.LoadAsync<Job>(jobId, cancellationToken);
        if (job is null) return null;

        var progress = await session.LoadAsync<JobProgress>(jobId, cancellationToken);
        var summary = JobReader.SummaryOf(job, progress);

        // Only the events say who cancelled
        var events = job.Status is JobStatus.Cancelled
            ? await session.Events.FetchStreamAsync(jobId, token: cancellationToken)
            : [];

        return new JobDetails
        {
            Id = job.Id,
            Kind = job.Kind,
            Status = job.Status,
            Url = job.Url,
            Host = job.Host,
            Request = job.Request,
            StartedBy = job.StartedBy,
            KeyId = job.KeyId,
            StartedAt = job.StartedAt,
            FinishedAt = job.FinishedAt,
            ExpiresAt = job.ExpiresAt,
            IsExpired = job.ExpiresAt <= time.GetUtcNow(),
            Error = job.Error,
            CancelledBy = events
                .Select(recorded => recorded.Data)
                .OfType<JobCancelled>()
                .LastOrDefault()?
                .By,
            Total = summary.Total,
            Completed = summary.Completed,
            Failed = summary.Failed,
            Skipped = progress?.Skipped ?? 0,
            Warnings = summary.Warnings,
            HasWebhook = progress?.WebhookEvents.Count > 0,
            TellsWebhookOfCancel =
                progress is { TellsOfCancel: true } && progress.WebhookEvents.Contains(WebhookEvent.Completed),
            KeptFor = TimeSpan.FromHours(options.CurrentValue.RetentionHours)
        };
    }

    public async Task<JobPageSlice> ListPagesAsync(
        Guid jobId, JobPageState? state, int? after, int count, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var query = Filtered(session.Query<JobPage>(), jobId, state);
        int? total = after is null
            ? await query.CountAsync(cancellationToken)
            : null;

        if (after is { } last) query = query.Where(page => page.Ordinal > last);

        var pages = await query
            .OrderBy(page => page.Ordinal)
            .Take(count + 1)
            .ToListAsync(cancellationToken);
        var rows = pages
            .Take(count)
            .Select(RowOf)
            .ToList();

        return new JobPageSlice(rows, pages.Count > count ? rows[^1].Ordinal : null, total);
    }

    public async Task<int> CountPagesAsync(Guid jobId, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        return await Filtered(session.Query<JobPage>(), jobId, state: null).CountAsync(cancellationToken);
    }

    public async Task<int> CountUnshownPagesAsync(
        Guid jobId, JobPageState? state, ShownPages shown, int atMost, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var ids = shown.Ids.ToArray();
        var query = Filtered(session.Query<JobPage>(), jobId, state).Where(page => !page.Id.IsOneOf(ids));

        if (shown is { UpTo: { } upTo, ReadEnd: { } end })
            query = query.Where(page => page.Ordinal <= upTo || page.Ordinal > end);
        else if (shown.UpTo is { } first)
            query = query.Where(page => page.Ordinal <= first);

        var unshown = await query
            .Select(page => page.Id)
            .Take(atMost)
            .ToListAsync(cancellationToken);

        return unshown.Count;
    }

    public async Task<IReadOnlyList<JobPageRow>> ReadPagesAsync(
        Guid jobId, IReadOnlyCollection<Guid> pageIds, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var pages = await session.LoadManyAsync<JobPage>(cancellationToken, pageIds.ToArray());

        return
        [
            .. pages
                .Where(page => page.JobId == jobId)
                .OrderBy(page => page.Ordinal)
                .Select(RowOf)
        ];
    }

    public async Task<JobPageContent?> ReadPageAsync(Guid jobId, Guid pageId, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var page = await session.LoadAsync<JobPage>(pageId, cancellationToken);
        if (page is null || page.JobId != jobId) return null;

        var result = await reader.ReadResultAsync(page, cancellationToken);
        var content = new JobPageContent
        {
            Page = RowOf(page),
            Title = page.Title is { } title ? Cut(title, MostOfTitle) : null,
            FetchedAt = page.FetchedAt,
            IsContentGone = result is null && page.State is JobPageState.Completed
        };

        return result is null
            ? content
            : WithResult(content, result);
    }

    public async Task<DeliveryList> ListDeliveriesAsync(Guid jobId, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var deliveries = session.Query<WebhookDelivery>().Where(delivery => delivery.JobId == jobId);

        var latest = await deliveries
            .OrderByDescending(delivery => delivery.Number)
            .Take(MostDeliveries)
            .ToListAsync(cancellationToken);
        var total = await deliveries.CountAsync(cancellationToken);
        var givenUp = await deliveries.CountAsync(
            delivery => delivery.State == WebhookDeliveryState.GivenUp, cancellationToken);

        var pageIds = latest
            .Select(delivery => delivery.PageId)
            .OfType<Guid>()
            .ToArray();
        var pages = await session.LoadManyAsync<JobPage>(cancellationToken, pageIds);
        var addressOf = pages.ToDictionary(page => page.Id, page => page.Url);

        var lane = await session.LoadAsync<WebhookLane>(jobId, cancellationToken);
        var isUnsigned = lane is { IsUnsigned: true };

        var rows = latest
            .Select(delivery => RowOf(delivery, isUnsigned, addressOf))
            .ToList();

        return new DeliveryList(rows, total, givenUp);
    }

    // Without a secret every pending event waits for one, also one that was not looked at yet, and none has a time
    private static DeliveryRow RowOf(WebhookDelivery delivery, bool isUnsigned, Dictionary<Guid, Uri> addressOf)
    {
        var isPending = delivery.State is WebhookDeliveryState.Pending;
        var waits = isPending && (isUnsigned || delivery.Error == WebhookClient.NoSecret);
        var told = waits
            ? delivery with
            {
                Error = WebhookClient.NoSecret
            }
            : delivery;

        return new DeliveryRow(
            delivery.Number,
            delivery.Event,
            delivery.PageId is { } id ? addressOf.GetValueOrDefault(id) : null,
            delivery.State,
            delivery.Tries,
            DeliveryWords.AnswerOf(told),
            isPending && !waits ? delivery.DueAt : null);
    }

    public async Task<JobStatus?> CancelAsync(Guid jobId, Caller caller, CancellationToken cancellationToken)
    {
        try
        {
            var job = await canceller.CancelAsync(jobId, caller, cancellationToken);
            return job.Status;
        }
        catch (CrawlstoneException exception) when (exception.Error.Code is ErrorCode.NotFound)
        {
            return null;
        }
    }

    public async Task<RunAgainPlan> PlanRunAgainAsync(Guid jobId, CancellationToken cancellationToken)
    {
        var (plan, _) = await PrepareAsync(jobId, cancellationToken);
        return plan;
    }

    public async Task<RunAgainResult> RunAgainAsync(
        Guid jobId, Caller caller, CancellationToken cancellationToken)
    {
        var (plan, start) = await PrepareAsync(jobId, cancellationToken);
        if (start is null) return new RunAgainResult(null, plan.Problem);

        try
        {
            var reference = await start(caller, cancellationToken);
            return new RunAgainResult(reference.Id, null);
        }
        catch (CrawlstoneException exception) when (exception.Error.Code is ErrorCode.BlockedAddress && plan.HasWebhook)
        {
            // The message can name the receiver's host
            return new RunAgainResult(null, "Nothing started. The address of its webhook isn't allowed anymore.");
        }
        catch (CrawlstoneException exception)
        {
            return new RunAgainResult(null, $"Nothing started. {exception.Error.Message}");
        }
    }

    private async Task<(RunAgainPlan Plan, Func<Caller, CancellationToken, Task<JobReference>>? Start)> PrepareAsync(
        Guid jobId, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var job = await session.LoadAsync<Job>(jobId, cancellationToken);
        if (job is null) return (RunAgainPlan.Impossible(NoSuchJob), null);
        if (job.Status is JobStatus.Running) return (RunAgainPlan.Impossible("This job is still running."), null);

        try
        {
            return job.Kind is JobKind.Crawl
                ? PrepareCrawl(job)
                : await PrepareBatchAsync(session, job, cancellationToken);
        }
        catch (Exception exception) when (exception is CrawlstoneException or JsonException)
        {
            return (RunAgainPlan.Impossible(RequestLost), null);
        }
    }

    private (RunAgainPlan, Func<Caller, CancellationToken, Task<JobReference>>) PrepareCrawl(Job job)
    {
        var request = requests.Open<CrawlRequest>(job);
        var plan = PlanOf(job, request.Scrape, request.Webhook) with
        {
            Url = request.Url
        };

        return (plan, (caller, ct) => starter.StartCrawlAsync(request, caller, key: null, ct, job.Facade));
    }

    private async Task<(RunAgainPlan, Func<Caller, CancellationToken, Task<JobReference>>?)> PrepareBatchAsync(
        IQuerySession session, Job job, CancellationToken cancellationToken)
    {
        var request = requests.Open<BatchRequest>(job);
        if (job.ExpiresAt <= time.GetUtcNow()) return (RunAgainPlan.Impossible(PagesDeleted), null);

        var count = await session.Query<JobPage>().CountAsync(page => page.JobId == job.Id, cancellationToken);
        if (count == 0) return (RunAgainPlan.Impossible("This batch had no address that could be scraped."), null);

        var plan = PlanOf(job, request.Scrape, request.Webhook) with
        {
            Addresses = count
        };

        return (plan, StartAsync);

        async Task<JobReference> StartAsync(Caller caller, CancellationToken ct)
        {
            var again = request with
            {
                Urls = await AddressesOfAsync(job.Id, ct)
            };

            return await starter.StartBatchAsync(again, caller, key: null, ct, job.Facade);
        }
    }

    private async Task<IReadOnlyList<string>> AddressesOfAsync(Guid jobId, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var urls = await session
            .Query<JobPage>()
            .Where(page => page.JobId == jobId)
            .OrderBy(page => page.Ordinal)
            .Select(page => page.Url)
            .ToListAsync(cancellationToken);

        return [.. urls.Select(url => url.AbsoluteUri)];
    }

    private static RunAgainPlan PlanOf(Job job, ScrapeOptions scrape, JobWebhook? webhook) =>
        new()
        {
            Kind = job.Kind,
            SendsHeaders = scrape.Request.Headers.Count > 0,
            RunsActions = scrape.Browser.Actions.Count > 0,
            HasWebhook = webhook is not null
        };

    private static IQueryable<JobPage> Filtered(IQueryable<JobPage> pages, Guid jobId, JobPageState? state)
    {
        pages = pages.Where(page => page.JobId == jobId);
        if (state is { } wanted) pages = pages.Where(page => page.State == wanted);

        return pages;
    }

    private static JobPageRow RowOf(JobPage page) =>
        new(page.Id, page.Ordinal, page.Url, page.State, page.StatusCode, page.Rung, page.DurationMs, page.ErrorCode,
            page.Error, page.IsFromCache);

    private static JobPageContent WithResult(JobPageContent content, ScrapeResult result)
    {
        var links = (result.Links?.Select(link => link.Url.ToString()) ?? [])
            .Select(HttpAddressOf)
            .OfType<Uri>()
            .ToList();

        return content with
        {
            Texts = TextsOf(result),
            Links = Shown(links),
            LinkCount = links.Count,
            Screenshots =
            [
                .. result.Screenshot is null ? [] : new[] { result.Screenshot.Url },
                .. result.Actions?.Screenshots.Select(file => file.Url) ?? []
            ],
            Pdfs = [.. result.Actions?.Pdfs.Select(file => file.Url) ?? []],
            Warnings = result.Warnings
        };
    }

    private static List<Uri> Shown(IReadOnlyList<Uri> links)
    {
        var length = 0;

        return
        [
            .. links
                .Where(link => link.AbsoluteUri.Length <= MostOfAddress)
                .Take(MostLinks)
                .TakeWhile(link => (length += link.AbsoluteUri.Length) <= MostCharacters)
        ];
    }

    private static Uri? HttpAddressOf(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var url)
        && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
            ? url
            : null;

    private static List<PageText> TextsOf(ScrapeResult result)
    {
        var texts = new List<PageText>();
        Add("Markdown", "markdown", result.Markdown);
        Add("Summary", "text", result.Summary);
        Add("Answer", "text", result.Answer);
        Add("Highlights", "text", result.Highlights);
        Add("JSON", "json", result.Json?.GetRawText());
        Add("HTML", "html", result.Html);
        Add("Raw HTML", "html", result.RawHtml);
        Add(
            "Images", "text",
            result.Images is { Count: > 0 } images ? string.Join('\n', images.Select(image => image.Url)) : null);

        Add("Emails", "text", Lines(result.Emails));
        Add("Phone numbers", "text", Lines(result.PhoneNumbers));
        Add(
            "Attributes", "json",
            result.Attributes is { } attributes ? JsonSerializer.Serialize(attributes, CrawlstoneJson.Options) : null);

        return texts;

        static string? Lines(IReadOnlyList<string>? values) => values is null ? null : string.Join('\n', values);

        void Add(string title, string language, string? text)
        {
            if (string.IsNullOrEmpty(text)) return;

            texts.Add(new PageText(title, language, Cut(text, MostCharacters), text.Length > MostCharacters));
        }
    }

    private static string Cut(string text, int most)
    {
        if (text.Length <= most) return text;

        // Not between the halves of a pair, which would leave a character nobody can read
        var length = char.IsHighSurrogate(text[most - 1]) ? most - 1 : most;

        return text[..length];
    }
}
