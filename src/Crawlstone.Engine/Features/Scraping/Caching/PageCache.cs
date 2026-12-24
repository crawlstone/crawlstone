using System.Text;
using Crawlstone.Engine.Features.Content;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Infrastructure.Blobs;
using Marten;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Crawlstone.Engine.Features.Scraping.Caching;

/// <summary>Fetched pages in Postgres. A scrape never fails for it: what can't be read is a miss.</summary>
internal sealed class PageCache(
    IDocumentStore store, IBlobStore blobs, IOptionsMonitor<PageCacheOptions> options, TimeProvider time,
    NetworkClock clock, ILogger<PageCache> logger)
{
    // Two fetches of one page end at the same time, and the first one's body has to go with its entry
    private const string LockEntry = "select pg_advisory_xact_lock(hashtextextended($1, 0))";

    private const string UnknownType = "application/octet-stream";

    // A fetch takes about as long, so waiting any longer for the database gains nothing
    public static readonly TimeSpan ReadLimit = TimeSpan.FromSeconds(2);

    // A database that hangs may not hold back a page that is already there
    private static readonly TimeSpan WriteLimit = TimeSpan.FromSeconds(10);

    // What describes the page. A cookie or an id the site gave to one visitor is nobody else's
    private static readonly HashSet<string> SafeHeaders =
        new(
            ["Content-Disposition", "Content-Language", "ETag", "Last-Modified", "X-Robots-Tag"],
            StringComparer.OrdinalIgnoreCase);

    public async Task<ObtainedPage?> FindAsync(PageQuery query, CancellationToken cancellationToken)
    {
        if (!query.ReadsCache) return null;

        using var limit = new Deadline(ReadLimit, clock, cancellationToken);

        try
        {
            // Not only cancelled: a connection that is dead takes its time to notice
            return await ReadAsync(query, limit.Token).WaitAsync(limit.Token);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "The page cache can't be read");
            return null;
        }
    }

    /// <summary>Keeps the page when it is worth it, never throwing.</summary>
    public async Task StoreAsync(PageQuery query, FetchOutcome outcome)
    {
        if (!IsWorthKeeping(outcome)) return;

        using var limit = new CancellationTokenSource(WriteLimit, clock.Provider);

        try
        {
            await SaveAsync(query, outcome, limit.Token);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "A page can't be written to the cache");
        }
    }

    /// <summary>Drops this very page, not one another request has stored in its place; never throwing.</summary>
    public async Task RemoveAsync(PageQuery query, FetchedPage page)
    {
        using var limit = new CancellationTokenSource(WriteLimit, clock.Provider);

        try
        {
            await DeleteAsync(query, page, limit.Token);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "A page can't be taken out of the cache");
        }
    }

    private async Task DeleteAsync(PageQuery query, FetchedPage page, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        await LockAsync(session, query.CacheId, cancellationToken);

        var entry = await session.LoadAsync<CachedPage>(query.CacheId, cancellationToken);
        if (entry is null) return;

        var body = await ReadBodyAsync(entry, cancellationToken);
        if (body is not null && !body.AsSpan().SequenceEqual(page.Body)) return;

        await blobs.DeleteAsync(session, entry.BodyBlob, cancellationToken);
        session.Delete(entry);
        await session.SaveChangesAsync(cancellationToken);
    }

    private async Task<ObtainedPage?> ReadAsync(PageQuery query, CancellationToken cancellationToken)
    {
        var entry = await LoadAsync(query, cancellationToken);
        if (entry is null) return null;

        var body = await ReadBodyAsync(entry, cancellationToken);

        return body is null
            ? null
            : new ObtainedPage(OutcomeOf(entry, body), CacheStatus.Hit, entry.FetchedAt);
    }

    private async Task<CachedPage?> LoadAsync(PageQuery query, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var entry = await session.LoadAsync<CachedPage>(query.CacheId, cancellationToken);

        return entry is not null && query.IsSatisfiedBy(entry, time.GetUtcNow())
            ? entry
            : null;
    }

    // Null when a newer page has replaced this one in between
    private async Task<byte[]?> ReadBodyAsync(CachedPage entry, CancellationToken cancellationToken)
    {
        await using var blob = await blobs.OpenAsync(entry.BodyBlob, cancellationToken);
        if (blob is null) return null;

        var body = new byte[blob.Size];
        await blob.Content.ReadExactlyAsync(body, cancellationToken);

        return body;
    }

    // Entry and body in one transaction, so neither is ever there without the other
    private async Task SaveAsync(PageQuery query, FetchOutcome outcome, CancellationToken cancellationToken)
    {
        var page = outcome.Page;
        var now = time.GetUtcNow();
        var expiresAt = now.AddDays(options.CurrentValue.RetentionDays);

        await using var session = store.LightweightSession();
        await LockAsync(session, query.CacheId, cancellationToken);

        var replaced = await session.LoadAsync<CachedPage>(query.CacheId, cancellationToken);
        if (replaced is not null) await blobs.DeleteAsync(session, replaced.BodyBlob, cancellationToken);

        using var body = new MemoryStream(page.Body, writable: false);
        var token = await blobs.SaveAsync(
            session, body, page.ContentType ?? UnknownType, expiresAt, cancellationToken);

        session.Store(new CachedPage
        {
            Id = query.CacheId,
            Url = page.RequestedUrl,
            FinalUrl = page.FinalUrl,
            StatusCode = page.StatusCode,
            ContentType = page.ContentType,
            Encoding = page.DeclaredEncoding?.WebName,
            Rung = outcome.Rung,
            IsRendered = page.IsRendered,
            WaitedMs = (long)query.Wait.TotalMilliseconds,
            WaitedForSelector = query.WaitSelector,
            BlocksAds = query.BlockAds,
            FetchedAt = now,
            ExpiresAt = expiresAt,
            BodyBlob = token,
            Headers = SafeHeadersOf(page),
            // Those of a request with a screenshot are about the picture, which is not kept
            Warnings = query.Screenshot is null ? outcome.Warnings : outcome.ContentWarnings
        });

        await session.SaveChangesAsync(cancellationToken);
    }

    private async Task LockAsync(IDocumentSession session, string id, CancellationToken cancellationToken)
    {
        await session.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(LockEntry, session.Connection);
        command.Parameters.Add(new() { Value = id });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static bool IsWorthKeeping(FetchOutcome outcome) =>
        outcome.Page.StatusCode is >= 200 and < 300
        && outcome.Page.Body.Length <= ContentReader.MaxBodyBytes
        && outcome.HasPage;

    private static Dictionary<string, string> SafeHeadersOf(FetchedPage page) =>
        page.Headers
            .Where(header => SafeHeaders.Contains(header.Key))
            .ToDictionary(StringComparer.OrdinalIgnoreCase);

    private static FetchOutcome OutcomeOf(CachedPage entry, byte[] body)
    {
        var page = new FetchedPage(
            RequestedUrl: entry.Url,
            FinalUrl: entry.FinalUrl,
            StatusCode: entry.StatusCode,
            ContentType: entry.ContentType,
            Headers: entry.Headers.ToDictionary(StringComparer.OrdinalIgnoreCase),
            Body: body,
            DeclaredEncoding: entry.Encoding is null ? null : Encoding.GetEncoding(entry.Encoding),
            IsRendered: entry.IsRendered,
            Screenshot: null,
            Actions: null);

        return new FetchOutcome(page, entry.Rung, Attempts: [])
        {
            Warnings = entry.Warnings
        };
    }
}
