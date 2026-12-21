using System.Collections.Concurrent;
using System.Text;
using Flint.Features.Fetching.Http;
using Flint.Infrastructure.Errors;
using Marten;
using Microsoft.Extensions.Options;

namespace Flint.Features.Fetching.Robots;

/// <summary>Whether a site lets Flint fetch a page (docs/plan/20-fetch-engine.md §6).</summary>
internal sealed class RobotsPolicy(
    RedirectFollower redirects,
    IDocumentStore store,
    TimeProvider time,
    NetworkClock clock,
    IOptionsMonitor<FetchingOptions> options)
{
    private const string Unverified = "#unverified";

    // RFC 9309 asks for at least 500 KiB
    private static readonly BodyLimit Limit = new(500 * 1024, CutsOff: true);

    private static readonly TimeSpan FetchLimit = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    private static readonly TimeSpan FailureLifetime = TimeSpan.FromMinutes(10);

    // One request per file, however many pages of a site start together
    private readonly ConcurrentDictionary<string, Lazy<Task<RobotsEntry>>> _pending = new();

    /// <summary>Allows everything while robots.txt is switched off, without asking for it.</summary>
    public async Task<RobotsVerdict> CheckAsync(Uri url, RobotsAccess access, CancellationToken cancellationToken)
    {
        if (!options.CurrentValue.RespectRobots) return RobotsVerdict.Allowed;

        var agent = options.CurrentValue.RobotsAgent;
        var entry = await LoadOrFetchAsync(url, access, cancellationToken);
        if (entry.Failure is not null) return new RobotsVerdict(entry.Failure, TimeSpan.Zero);

        var file = RobotsFile.Parse(entry.Content, agent);
        var denial = file.Allows(url)
            ? null
            : $"The robots.txt of {url.IdnHost} asks {agent} not to fetch this page";

        return new RobotsVerdict(denial, file.CrawlDelay);
    }

    /// <summary>The file itself, for the sitemaps it names; one that can't be read names none.</summary>
    public async Task<RobotsFile> ReadAsync(Uri url, RobotsAccess access, CancellationToken cancellationToken)
    {
        var entry = await LoadOrFetchAsync(url, access, cancellationToken);

        return RobotsFile.Parse(entry.Content, options.CurrentValue.RobotsAgent);
    }

    private async Task<RobotsEntry> LoadOrFetchAsync(Uri url, RobotsAccess access, CancellationToken cancellationToken)
    {
        var origin = Origins.Of(url);
        var id = access.SkipTls && url.Scheme == Uri.UriSchemeHttps
            ? origin + Unverified
            : origin;

        // Shared, so it runs on its own limit and a caller that gives up leaves the others their answer
        var file = new Uri($"{origin}/robots.txt");
        var pending = _pending.GetOrAdd(
            id, key => new Lazy<Task<RobotsEntry>>(() => LoadOrFetchAsync(key, file, access)));

        return await pending.Value.WaitAsync(cancellationToken);
    }

    // Looks into the store itself: a caller that looked before it might have missed what the last fetch just stored
    private async Task<RobotsEntry> LoadOrFetchAsync(string id, Uri url, RobotsAccess access)
    {
        try
        {
            await using var session = store.LightweightSession();
            var known = await session.LoadAsync<RobotsEntry>(id);
            if (known is not null && known.ExpiresAt > time.GetUtcNow()) return known;

            var entry = await FetchAsync(id, url, access);
            session.Store(entry);
            await session.SaveChangesAsync();

            return entry;
        }
        finally
        {
            _pending.TryRemove(id, out _);
        }
    }

    private async Task<RobotsEntry> FetchAsync(string id, Uri url, RobotsAccess access)
    {
        var visit = new HttpVisit(url, access.Egress, Limit)
        {
            SkipTls = access.SkipTls,
            Purpose = FetchPurpose.Robots
        };

        using var timeout = new CancellationTokenSource(FetchLimit, clock.Provider);

        try
        {
            var answer = await redirects.FollowAsync(visit, EnterFreely, timeout.Token);
            return EntryOf(id, answer);
        }
        catch (FlintException exception)
        {
            return Failed(id, $"could not be read: {exception.Message}");
        }
        catch (OperationCanceledException)
        {
            return Failed(id, $"did not answer within {FetchLimit.TotalSeconds:0} seconds");
        }
    }

    // Outside the gate: a page that waits for this answer would otherwise wait behind the pages that wait for it
    private static Task<IDisposable?> EnterFreely(Uri url, bool isNewOrigin, CancellationToken cancellationToken) =>
        Task.FromResult<IDisposable?>(null);

    private RobotsEntry EntryOf(string id, HttpAnswer answer)
    {
        if (answer.StatusCode is 429 or >= 500) return Failed(id, $"answered {answer.StatusCode}");

        // Postgres stores no NUL character, and a file with one is broken anyway
        var content = answer.IsSuccess
            ? Encoding.UTF8.GetString(answer.Body).Replace("\0", "", StringComparison.Ordinal)
            : "";

        return new RobotsEntry
        {
            Id = id,
            Content = content,
            ExpiresAt = time.GetUtcNow() + Lifetime
        };
    }

    private RobotsEntry Failed(string id, string what) =>
        new()
        {
            Id = id,
            Failure = $"robots.txt {what}, so the page may not be fetched",
            ExpiresAt = time.GetUtcNow() + FailureLifetime
        };
}
