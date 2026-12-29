using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Marten;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Fetch.Robots;

// Whether a site lets Crawlstone fetch a page
internal sealed class RobotsPolicy(
    EgressNetwork network,
    RedirectFollower redirects,
    IDocumentStore store,
    TimeProvider time,
    NetworkClock clock,
    IOptionsMonitor<FetchingOptions> options)
{
    private const string Unverified = "#unverified";

    // As many sites as run at the same time by far, and small next to what the pages take
    private const int KnownFiles = 500;

    // RFC 9309 asks for at least 500 KiB
    private static readonly BodyLimit Limit = new(500 * 1024, CutsOff: true);

    private static readonly TimeSpan FetchLimit = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    private static readonly TimeSpan FailureLifetime = TimeSpan.FromMinutes(10);

    // Long enough to spare a crawl a request per page, and soon over when it was the proxy that refused
    private static readonly TimeSpan DoubtLifetime = TimeSpan.FromMinutes(1);

    // How long a site may take to accept a connection once it left robots.txt unanswered
    private static readonly TimeSpan DialLimit = TimeSpan.FromSeconds(2);

    // Parsed, since a crawl asks for each of its pages
    private readonly ExpiringCache<KnownRobots> _known = new(KnownFiles, time);

    // Apart from them, since the first to end would leave a full cache: each doubt would drop the one before
    private readonly ExpiringCache<KnownRobots> _doubted = new(KnownFiles, time);

    // One request per file, however many pages of a site start together
    private readonly ConcurrentDictionary<(string Id, Egress Egress), Lazy<Task<KnownRobots>>> _pending = new();

    // Allows all, unasked, when robots.txt is off; throws what keeps the site itself from being reached
    public async Task<RobotsVerdict> CheckAsync(Uri url, RobotsAccess access, CancellationToken cancellationToken)
    {
        if (!options.CurrentValue.RespectRobots) return RobotsVerdict.Allowed;

        var robots = await FindAsync(url, access, cancellationToken);
        if (robots.Failure is not null) return new RobotsVerdict(robots.Failure, TimeSpan.Zero);

        var denial = robots.File.Allows(url)
            ? null
            : $"The robots.txt of {url.IdnHost} asks {robots.Agent} not to fetch this page";

        return new RobotsVerdict(denial, robots.File.CrawlDelay);
    }

    // The file itself, for the sitemaps it names; one that can't be read names none
    public async Task<RobotsFile> ReadAsync(Uri url, RobotsAccess access, CancellationToken cancellationToken)
    {
        try
        {
            var robots = await FindAsync(url, access, cancellationToken);
            return robots.File;
        }
        catch (CrawlstoneException)
        {
            return RobotsFile.Empty;
        }
    }

    private async Task<KnownRobots> FindAsync(Uri url, RobotsAccess access, CancellationToken cancellationToken)
    {
        // Over http too, which may redirect to an https that nobody checked
        var origin = Origins.Of(url);
        var id = access.SkipTls
            ? origin + Unverified
            : origin;

        if (Remembered(id, access) is { } known) return known;

        // Shared, so it runs on its own limit and a caller that gives up leaves the others their answer
        var file = new Uri($"{origin}/robots.txt");
        var pending = _pending.GetOrAdd(
            (id, access.Egress), _ => new Lazy<Task<KnownRobots>>(() => LoadOrFetchAsync(id, file, access)));

        return await pending.Value.WaitAsync(cancellationToken);
    }

    private KnownRobots? Remembered(string id, RobotsAccess access) =>
        FindUsable(_known, id, access)
        ?? (access.Egress.Proxy is { } proxy
            ? FindUsable(_doubted, KeyOf(id, proxy), access)
            : null);

    // Neither rules read for the agent of a changed setting are of use, nor, through a proxy, what failed without one
    private KnownRobots? FindUsable(ExpiringCache<KnownRobots> cache, string key, RobotsAccess access) =>
        cache.Find(key) is { } known
        && known.Agent == options.CurrentValue.RobotsAgent
        && (known.Failure is null || access.Egress.Proxy is null)
            ? known
            : null;

    // Looks again itself: a caller that looked before it might have missed what the last fetch just stored
    private async Task<KnownRobots> LoadOrFetchAsync(string id, Uri url, RobotsAccess access)
    {
        try
        {
            if (Remembered(id, access) is { } known) return known;

            var agent = options.CurrentValue.RobotsAgent;
            var reading = await LoadOrFetchEntryAsync(id, url, access);
            var robots = new KnownRobots(agent, reading.Entry.Failure, RobotsFile.Parse(reading.Entry.Content, agent));
            Remember(id, access, reading, robots);

            return robots;
        }
        finally
        {
            _pending.TryRemove((id, access.Egress), out _);
        }
    }

    // What a proxy may have said itself holds for that proxy alone, and a failure not even there
    private void Remember(string id, RobotsAccess access, Reading reading, KnownRobots robots)
    {
        if (reading.IsOfSite)
            _known.Store(id, robots, reading.Entry.ExpiresAt);
        else if (robots.Failure is null && access.Egress.Proxy is { } proxy)
            _doubted.Store(KeyOf(id, proxy), robots, reading.Entry.ExpiresAt);
    }

    // The user as well, since a seller may have one address for all its customers
    private static string KeyOf(string id, EgressProxy proxy) => $"{id} {proxy.Address} {proxy.User}";

    private async Task<Reading> LoadOrFetchEntryAsync(string id, Uri url, RobotsAccess access)
    {
        await using var session = store.LightweightSession();
        var known = await session.LoadAsync<RobotsEntry>(id);
        if (known is { Failure: null } && known.ExpiresAt > time.GetUtcNow()) return new Reading(known, IsOfSite: true);

        // A failure stays in memory: stored, it would outlive a restart that corrects the way out
        var reading = await FetchAsync(id, url, access);
        if (reading.Entry.Failure is not null || !reading.IsOfSite) return reading;

        session.Store(reading.Entry);
        await session.SaveChangesAsync();

        return reading;
    }

    private async Task<Reading> FetchAsync(string id, Uri url, RobotsAccess access)
    {
        var visit = new HttpVisit(url, access.Egress, Limit)
        {
            SkipTls = access.SkipTls,
            Purpose = FetchPurpose.Robots,
            Traffic = access.Traffic
        };

        var asked = url;
        var isCarried = false;
        using var timeout = new CancellationTokenSource(FetchLimit, clock.Provider);

        try
        {
            var answer = await redirects.FollowAsync(visit, EnterFreely, timeout.Token);
            return ReadingOf(id, answer, isCarried, access);
        }
        catch (CrawlstoneException exception) when (IsOfFile(exception, asked, url))
        {
            return Failed(id, Unread($"could not be read: {exception.Message}"), access);
        }
        catch (OperationCanceledException)
        {
            await EnsureReachableAsync(asked, access);
            return Failed(id, Unread($"did not answer within {FetchLimit.TotalSeconds:0} seconds"), access);
        }

        // Outside the gate: a page that waits for this answer would otherwise wait behind the pages that wait for it
        Task<IDisposable?> EnterFreely(Uri hop, bool isNewOrigin, CancellationToken cancellationToken)
        {
            asked = hop;
            isCarried |= access.Egress.Proxy?.Carries(hop) ?? false;

            return Task.FromResult<IDisposable?>(null);
        }
    }

    // Rather than of the proxy, or of the site as a whole
    private static bool IsOfFile(CrawlstoneException exception, Uri asked, Uri file) =>
        !NetworkFailures.IsLikelyOfProxy(exception)
        && (asked.IdnHost != file.IdnHost || !IsUnreachable(exception));

    // The page would end the same, so its caller learns that the site is down and nothing about robots.txt
    private static bool IsUnreachable(CrawlstoneException exception) =>
        exception.Error.Code is ErrorCode.TlsFailed or ErrorCode.DnsFailed
        || NetworkFailures.StageOf(exception) is FailureStage.Unreachable;

    private async Task EnsureReachableAsync(Uri url, RobotsAccess access)
    {
        try
        {
            var site = new DnsEndPoint(url.IdnHost, url.Port);
            await using var connection = await network.DialAsync(
                site, access.Egress, CancellationToken.None, DialLimit, access.Traffic);
        }
        catch (Exception exception)
        {
            throw NetworkFailures.TranslateDial(exception, url);
        }
    }

    private Reading ReadingOf(string id, HttpAnswer answer, bool isCarried, RobotsAccess access)
    {
        if (answer.StatusCode is 429 or >= 500)
        {
            // Over a proxy it may be the proxy that refuses
            var failure = isCarried
                ? Unread($"answered {answer.StatusCode}")
                : RefusedWith(answer.StatusCode);

            return Failed(id, failure, access);
        }

        // Postgres stores no NUL character, and a file with one is broken anyway
        var content = answer.IsSuccess
            ? Encoding.UTF8.GetString(answer.Body).Replace("\0", "", StringComparison.Ordinal)
            : "";

        var isOfSite = !isCarried || IsWordOfSite(answer);
        var entry = new RobotsEntry
        {
            Id = id,
            Content = content,
            ExpiresAt = time.GetUtcNow() + (isOfSite ? Lifetime : DoubtLifetime)
        };

        return new Reading(entry, isOfSite);
    }

    // A proxy refuses with a status of its own, a 402 or a 403 for example, also behind a redirect of its own
    private static bool IsWordOfSite(HttpAnswer answer) => answer.IsSuccess || answer.StatusCode is 404 or 410;

    private static string Unread(string what) => $"robots.txt {what}, so the page may not be fetched";

    // Mostly a firewall that keeps Crawlstone out, while the file itself may allow the page
    private static string RefusedWith(int status) =>
        $"The site refused Crawlstone's request for its robots.txt with HTTP {status}. "
        + "What the file allows is not known, so the page was not fetched.";

    // What failed behind a proxy may be the proxy's fault, and the next one may do better
    private Reading Failed(string id, string failure, RobotsAccess access)
    {
        var entry = new RobotsEntry
        {
            Id = id,
            Failure = failure,
            ExpiresAt = time.GetUtcNow() + FailureLifetime
        };

        return new Reading(entry, IsOfSite: access.Egress.Proxy is null);
    }

    private sealed record Reading(RobotsEntry Entry, bool IsOfSite);
}
