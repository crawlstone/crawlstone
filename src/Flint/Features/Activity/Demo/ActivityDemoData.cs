using System.Text.Json;
using Flint.Features.ApiKeys;
using Flint.Features.Fetching;
using Flint.Features.Jobs;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.DemoData;
using Flint.Infrastructure.Errors;
using Marten;
using Weasel.Core;

namespace Flint.Features.Activity.Demo;

/// <summary>
/// Two keys, a week of requests (`--seed-demo-requests` sets how many) and two jobs that run. The same seed and ids
/// every time, so another run moves the data to now and adds nothing twice.
/// </summary>
internal sealed class ActivityDemoData(
    IDocumentStore store, ApiKeyAdministration keys, IConfiguration configuration, TimeProvider time) : IDemoData
{
    private const int DefaultRequests = 2_000;

    private const int BatchSize = 2_000;

    private static readonly string[] KeyNames = ["Price monitor", "Newsletter import"];

    private static readonly string[] Hosts =
        ["shop.example", "news.example", "docs.example", "catalog.example", "blog.example", "status.example"];

    private static readonly string[] Paths =
        ["/", "/products/42", "/articles/summer-sale", "/pricing", "/changelog", "/search?q=fence&page=2"];

    private static readonly string[] Queries = ["best running shoes", "postgres full text search", "city council vote"];

    private static readonly ErrorCode[] Errors =
        [ErrorCode.Timeout, ErrorCode.DnsFailed, ErrorCode.ConnectionFailed, ErrorCode.RobotsDenied];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var demoKeys = await IssueKeysAsync(cancellationToken);
        await SeedRequestsAsync(demoKeys, cancellationToken);
        await SeedJobsAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<LoggedKey>> IssueKeysAsync(CancellationToken cancellationToken)
    {
        var existing = await keys.ListAsync(cancellationToken);
        var by = new Caller(CallerKind.User, null, "Demo data");

        foreach (var name in KeyNames.Where(name => existing.All(overview => overview.Key.Name != name)))
        {
            await keys.IssueAsync(new IssueApiKey(name), by, cancellationToken);
        }

        var all = await keys.ListAsync(cancellationToken);

        return
        [
            .. all
                .Where(overview => KeyNames.Contains(overview.Key.Name))
                .Select(overview => new LoggedKey(overview.Key.Id, overview.Key.Name))
        ];
    }

    private async Task SeedRequestsAsync(IReadOnlyList<LoggedKey> demoKeys, CancellationToken cancellationToken)
    {
        var count = configuration.GetValue("seed-demo-requests", DefaultRequests);
        var week = new DemoWeek(count, time.GetUtcNow(), demoKeys, new Random(21));

        foreach (var batch in Enumerable.Range(0, count).Chunk(BatchSize))
        {
            var records = batch
                .Select(number => RecordOf(number, week))
                .ToList();

            await store.BulkInsertAsync(
                records, BulkInsertMode.OverwriteExisting, BatchSize, cancellationToken);
        }
    }

    // Spread evenly over seven days, the newest a few seconds old
    private static RequestRecord RecordOf(int number, DemoWeek week)
    {
        var (count, now, demoKeys, random) = week;
        var at = now - TimeSpan.FromSeconds(5) - TimeSpan.FromDays(7) * number / count;
        var kind = random.Next(10) switch
        {
            < 6 => RequestKind.Scrape,
            < 8 => RequestKind.Search,
            8 => RequestKind.Map,
            _ => RequestKind.JobPage
        };

        var outcome = random.Next(100) switch
        {
            < 5 => RequestOutcome.Failed,
            < 7 => RequestOutcome.Cancelled,
            _ => RequestOutcome.Succeeded
        };

        var host = kind is RequestKind.Search ? null : Hosts[random.Next(Hosts.Length)];
        var target = host is null
            ? Queries[random.Next(Queries.Length)]
            : $"https://{host}{Paths[random.Next(Paths.Length)]}";

        var key = demoKeys.Count == 0 || number % 3 == 0 ? null : demoKeys[number % demoKeys.Count];
        var error = outcome is RequestOutcome.Failed
            ? Errors[random.Next(Errors.Length)]
            : (ErrorCode?)null;
        var durationMs = (long)Math.Exp(5 + random.NextDouble() * 4);
        var fetch = FetchOf(kind, outcome, durationMs, random);

        return new RequestRecord
        {
            Id = new Guid(number, 0x0521, 0x4000, 0x80, 0, 0, 0, 0, 0, 0, 1),
            Kind = kind,
            At = at,
            DurationMs = durationMs,
            Outcome = outcome,
            CallerKind = CallerOf(kind, key),
            KeyId = key?.Id,
            CallerName = key?.Name ?? "Anna Gruber",
            Target = target,
            Host = host,
            Options = """{"formats":[{"type":"markdown"}],"onlyMainContent":true}""",
            ErrorCode = error is { } code ? ErrorCatalog.Of(code).Code : null,
            ErrorMessage = error is null ? null : "The site gave no answer the request could use.",
            Fetch = fetch,
            // Only a page that was read can have been cut
            Warnings = number % 17 == 0 && fetch is not null && outcome is RequestOutcome.Succeeded
                ? ["The page was cut at its size limit."]
                : []
        };
    }

    private static CallerKind CallerOf(RequestKind kind, LoggedKey? key) =>
        (kind, key) switch
        {
            (RequestKind.JobPage, _) => CallerKind.Job,
            (_, null) => CallerKind.User,
            _ => CallerKind.ApiKey
        };

    private static RequestFetch? FetchOf(
        RequestKind kind, RequestOutcome outcome, long durationMs, Random random)
    {
        if (kind is RequestKind.Search or RequestKind.Map) return null;

        var rung = (FetchRung)random.Next(4);
        var total = TimeSpan.FromMilliseconds(durationMs);
        List<FetchAttempt> attempts = [];
        if (rung is not FetchRung.Http)
            attempts.Add(new(FetchRung.Http, AttemptOutcome.Blocked, "The site answered 403.", 403, total / 3));

        var last = outcome is RequestOutcome.Failed
            ? new FetchAttempt(rung, AttemptOutcome.Failed, "No answer in time.", null, total / 2)
            : new FetchAttempt(rung, AttemptOutcome.Ok, null, 200, total / 2);
        attempts.Add(last);

        return new RequestFetch(
            last.StatusCode,
            outcome is RequestOutcome.Succeeded ? rung : null,
            random.Next(4) == 0 ? "hit" : "miss",
            attempts);
    }

    // Their progress is dated ahead, so the sweep doesn't end them for a day
    private async Task SeedJobsAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        DemoJob[] running =
        [
            new(1, JobKind.Crawl, new Uri("https://docs.example/"), 128, 74, now.AddMinutes(-4)),
            new(2, JobKind.Batch, null, 40, 31, now.AddMinutes(-1))
        ];

        await using var session = store.LightweightSession();
        session.Store(running.Select(JobOf).ToArray());
        session.Store(running.Select(ProgressOf).ToArray());
        await session.SaveChangesAsync(cancellationToken);
    }

    private static Job JobOf(DemoJob job) =>
        new()
        {
            Id = IdOf(job),
            Kind = job.Kind,
            Status = JobStatus.Running,
            Url = job.Url,
            Host = job.Url?.Host,
            Request = JsonSerializer.SerializeToElement(new { }),
            ProtectedRequest = "",
            StartedBy = KeyNames[0],
            StartedAt = job.StartedAt
        };

    private static JobProgress ProgressOf(DemoJob job) =>
        new()
        {
            Id = IdOf(job),
            Status = JobStatus.Running,
            Discovered = job.Total,
            Pending = job.Total - job.Done,
            Completed = job.Done,
            LastProgressAt = job.StartedAt.AddDays(1)
        };

    private static Guid IdOf(DemoJob job) => new(job.Number, 0x0521, 0x4001, 0x80, 0, 0, 0, 0, 0, 0, 1);

    private sealed record DemoWeek(int Count, DateTimeOffset Now, IReadOnlyList<LoggedKey> Keys, Random Random);

    private sealed record DemoJob(int Number, JobKind Kind, Uri? Url, int Total, int Done, DateTimeOffset StartedAt);
}
