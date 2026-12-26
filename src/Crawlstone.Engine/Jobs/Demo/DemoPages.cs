using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Demo;

// The pages of a demo job: as many in each state as it counts, with the ids of the job
internal static class DemoPages
{
    private static readonly (string Code, string Message)[] Errors =
    [
        ("timeout", "The page did not answer in time."),
        ("dns_failed", "The host name could not be found."),
        ("connection_failed", "The connection was refused."),
        ("tls_failed", "The certificate of the site is not valid."),
        ("too_large", "The page is larger than the limit.")
    ];

    public static IReadOnlyList<JobPage> Of(DemoJob job, DateTimeOffset startedAt)
    {
        if (job.IsExpired) return [];

        List<JobPageState> states =
        [
            .. Enumerable.Repeat(JobPageState.Completed, job.Completed),
            .. Enumerable.Repeat(JobPageState.Failed, job.Failed),
            .. Enumerable.Repeat(JobPageState.Skipped, job.Skipped),
            .. Enumerable.Repeat(JobPageState.Cancelled, job.Cancelled),
            .. Enumerable.Range(0, job.Open)
                .Select(index => index < 4 ? JobPageState.Dispatched : JobPageState.Pending)
        ];

        // Failures and omissions stand among the others, not at the end
        var pages = states
            .Select((state, index) => (State: state, Place: index * 37 % states.Count, Index: index))
            .OrderBy(entry => entry.Place)
            .ThenBy(entry => entry.Index)
            .Select((entry, index) => PageOf(job, index + 1, entry.State, startedAt))
            .ToLookup(page => page.State is JobPageState.Completed);

        return
        [
            .. pages[true]
                .Select(WithPlace)
                .Select(page => WithSite(page, job))
                .Concat(pages[false])
                .OrderBy(page => page.Ordinal)
        ];
    }

    // One after the other, as if none had overtaken another
    private static JobPage WithPlace(JobPage page, int index) =>
        page with
        {
            Place = index + 1
        };

    // The first ones after the start lie on a site its links lead to
    private static JobPage WithSite(JobPage page, DemoJob job)
    {
        if (page.Place is not { } place || place < 2 || place > job.WithoutActions + 1) return page;

        var url = new Uri($"https://partner.example/pages/{page.Ordinal}");

        return page with
        {
            Url = url,
            UrlKey = PageKey.Of(url)
        };
    }

    public static Uri AddressOf(DemoJob job, int ordinal) =>
        ordinal == 1
            ? job.Address
            : new Uri(job.Address, $"/pages/{ordinal}");

    private static JobPage PageOf(DemoJob job, int ordinal, JobPageState state, DateTimeOffset startedAt)
    {
        var url = AddressOf(job, ordinal);
        var page = new JobPage
        {
            Id = new Guid(job.Number, 0x0522, 0x4001, 0x80, 0, 0, 0, 0, 0, (byte)(ordinal >> 8), (byte)ordinal),
            JobId = job.Id,
            Ordinal = ordinal,
            Url = url,
            UrlKey = PageKey.Of(url),
            Depth = ordinal == 1 ? 0 : 1 + ordinal % 3,
            State = state
        };

        return state switch
        {
            JobPageState.Completed => Fetched(page, startedAt),
            JobPageState.Failed => FailedPage(page, startedAt),
            JobPageState.Skipped => Skipped(page, job),
            _ => page
        };
    }

    private static JobPage Fetched(JobPage page, DateTimeOffset startedAt) =>
        page with
        {
            StatusCode = page.Ordinal % 13 == 0 ? 404 : 200,
            Title = page.Ordinal == 1 ? "Overview" : $"Page {page.Ordinal}",
            Rung = page.Ordinal % 5 == 0 ? FetchRung.Browser : FetchRung.Http,
            DurationMs = 180 + page.Ordinal * 97 % 2_300,
            FetchedAt = startedAt.AddSeconds(page.Ordinal % 900)
        };

    private static JobPage FailedPage(JobPage page, DateTimeOffset startedAt)
    {
        var (code, message) = Errors[page.Ordinal % Errors.Length];

        return page with
        {
            Attempts = 3,
            ErrorCode = code,
            Error = message,
            DurationMs = 30_000,
            FetchedAt = startedAt.AddSeconds(page.Ordinal % 900)
        };
    }

    private static JobPage Skipped(JobPage page, DemoJob job) =>
        job.Status is JobStatus.Failed || page.Ordinal % 2 == 0
            ? page with
            {
                ErrorCode = "robots_denied",
                Error = $"robots.txt of {page.Url.Host} does not allow this page."
            }
            : page with
            {
                ErrorCode = "out_of_scope",
                Error = "It led to an address that is not part of this crawl."
            };
}
