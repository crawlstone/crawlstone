using System.Globalization;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.ValueObjects;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Firecrawl.Jobs;

// Shows the native jobs in Firecrawl's shapes
internal sealed class CompatJobs(
    JobReader jobs, JobCanceller canceller, PublicAddress address, IOptionsMonitor<JobsOptions> options,
    TimeProvider time) : ICompatJobs
{
    private const string SkipField = "skip";

    private const int DocumentsAtOnce = 100;

    private const int ErrorsAtOnce = 200;

    private static readonly string RobotsDenied = ErrorCatalog.Of(ErrorCode.RobotsDenied).Code;

    private static readonly Dictionary<string, string> CompatCodes = Enum
        .GetValues<ErrorCode>()
        .Select(ErrorCatalog.Of)
        .ToDictionary(mapping => mapping.Code, mapping => mapping.CompatCode);

    public Task<CompatJobStatus> GetAsync(
        JobKind kind, Guid id, HttpRequest request, Caller caller, CancellationToken cancellationToken) =>
        GetAsync(new CompatJobPart(kind, id, SkipOf(request)), request, caller, cancellationToken);

    public async Task<CompatJobStatus> GetAsync(
        CompatJobPart part, HttpRequest request, Caller caller, CancellationToken cancellationToken)
    {
        var (kind, id, skip) = part;

        // The state first: once it says that the job has ended, no page comes after those read then
        var job = await FindAsync(kind, id, caller, cancellationToken);

        // The completed pages stand in the order they were completed, so `skip` is what the client has already
        var filter = new JobPageFilter(
            State: JobPageState.Completed,
            After: skip == 0 ? null : JobPageCursor.After(skip),
            Limit: DocumentsAtOnce,
            Include: JobPageExtra.Content);
        var pages = await jobs.ListPagesAsync(id, filter, caller, cancellationToken);
        var origin = address.For(request);

        return new CompatJobStatus
        {
            Id = job.Id,
            Status = StatusOf(job.Status),
            Total = TotalOf(job),
            Completed = job.Completed,
            CreditsUsed = job.Completed,
            CreatedAt = job.StartedAt.UtcDateTime,
            CompletedAt = job.FinishedAt?.UtcDateTime,
            Duration = DurationOf(job).TotalSeconds,
            ExpiresAt = ExpiryOf(job).UtcDateTime,
            Error = job.Error,
            Warning = job.Warnings is [] ? null : string.Join(" ", job.Warnings),
            Next = NextOf(origin, job, pages.Next),
            Data = DocumentsOf(pages.Items, origin)
        };
    }

    public async Task<CompatJobErrors> ListErrorsAsync(
        JobKind kind, Guid id, Caller caller, CancellationToken cancellationToken)
    {
        await FindAsync(kind, id, caller, cancellationToken);
        var failed = await ListAsync(id, JobPageState.Failed, caller, cancellationToken);
        var skipped = await ListAsync(id, JobPageState.Skipped, caller, cancellationToken);

        // A crawl leaves out what robots.txt closes, in a batch it is a page that failed
        var blocked = failed
            .Concat(skipped)
            .Where(page => page.ErrorCode == RobotsDenied)
            .Select(page => page.Url.OriginalString);
        var homepages = skipped.Where(page => page.ErrorCode == PageOmission.ExternalHomepage.Code);
        var errors = failed
            .Where(page => page.ErrorCode != RobotsDenied)
            .Concat(homepages)
            .Select(ErrorOf);

        return new CompatJobErrors([.. errors], [.. blocked]);
    }

    public async Task<CompatCancelled> CancelAsync(
        JobKind kind, Guid id, Caller caller, CancellationToken cancellationToken)
    {
        var job = await FindAsync(kind, id, caller, cancellationToken);
        if (job.Status is not JobStatus.Running) throw Ended(kind);

        // It may have come to its own end meanwhile
        var ended = await canceller.CancelAsync(id, caller, cancellationToken);
        if (ended.Status is not JobStatus.Cancelled) throw Ended(kind);

        return new CompatCancelled();
    }

    // Firecrawl forgets a job with its pages
    private async Task<JobSummary> FindAsync(
        JobKind kind, Guid id, Caller caller, CancellationToken cancellationToken)
    {
        var job = await jobs.GetAsync(id, caller, cancellationToken);
        var isGone = job.Kind != kind || job.ExpiresAt <= time.GetUtcNow();

        return isGone
            ? throw NotFound("There is no such job.")
            : job;
    }

    private async Task<IReadOnlyList<JobPageResult>> ListAsync(
        Guid id, JobPageState state, Caller caller, CancellationToken cancellationToken)
    {
        var found = new List<JobPageResult>();
        string? next = null;

        do
        {
            var filter = new JobPageFilter(State: state, After: next, Limit: ErrorsAtOnce);
            var pages = await jobs.ListPagesAsync(id, filter, caller, cancellationToken);
            found.AddRange(pages.Items);
            next = pages.Next;
        }
        while (next is not null);

        return found;
    }

    // What a cancelled job left open never comes, and a client may wait for both counts to meet
    private static int TotalOf(JobSummary job) =>
        job.Status is JobStatus.Running
            ? job.Total - job.Failed
            : job.Completed;

    private TimeSpan DurationOf(JobSummary job) => (job.FinishedAt ?? time.GetUtcNow()) - job.StartedAt;

    private DateTimeOffset ExpiryOf(JobSummary job) =>
        job.ExpiresAt ?? time.GetUtcNow().AddHours(options.CurrentValue.RetentionHours);

    private static string? NextOf(string origin, JobSummary job, string? cursor) =>
        cursor is null
            ? null
            : string.Create(
                CultureInfo.InvariantCulture,
                $"{origin}{CompatJobRoutes.UrlOf(job.Kind, job.Id)}?{SkipField}={JobPageCursor.PlaceOf(cursor)}");

    private static List<CompatDocument> DocumentsOf(IReadOnlyList<JobPageResult> pages, string origin)
    {
        var documents = new CompatDocuments(origin);

        return [.. pages.Select(DocumentOf)];

        CompatDocument DocumentOf(JobPageResult page) =>
            page.Content is { } content
                ? documents.Of(content, page.Url.OriginalString, [])
                : CompatDocuments.WithoutResult(page.Url.OriginalString);
    }

    private static CompatPageError ErrorOf(JobPageResult page) =>
        new(
            Id: page.Id,
            Timestamp: page.FetchedAt?.UtcDateTime,
            Url: page.Url.OriginalString,
            Code: page.ErrorCode is { } code ? CompatCodes.GetValueOrDefault(code, code.ToUpperInvariant()) : null,
            Error: page.Error ?? "The page could not be fetched."
        );

    private static int SkipOf(HttpRequest request)
    {
        var sent = request.Query[SkipField].ToString();
        if (sent.Length == 0) return 0;

        return int.TryParse(sent, NumberStyles.None, CultureInfo.InvariantCulture, out var skip)
            ? skip
            : throw CompatRefusals.Of(SkipField, $"`{SkipField}` must be a number, as `next` has it.");
    }

    private static string StatusOf(JobStatus status) =>
        status switch
        {
            JobStatus.Running => "scraping",
            JobStatus.Completed => "completed",
            JobStatus.Failed => "failed",
            JobStatus.Cancelled => "cancelled",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };

    // The SDKs read a 409 of a crawl as "nothing left to cancel"; of a batch the .NET SDK would only repeat it
    private static CrawlstoneException Ended(JobKind kind)
    {
        var code = kind is JobKind.Crawl
            ? ErrorCode.Conflict
            : ErrorCode.NotFound;

        return new CrawlstoneException(new CrawlstoneError(code, "This job has ended already."));
    }

    private static CrawlstoneException NotFound(string message) =>
        new(new CrawlstoneError(ErrorCode.NotFound, message));
}
