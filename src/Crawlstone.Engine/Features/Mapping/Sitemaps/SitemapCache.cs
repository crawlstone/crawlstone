using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping.Caching;
using Crawlstone.Engine.Infrastructure.Blobs;
using Marten;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

/// <summary>Sitemaps in Postgres, for a day. A map never fails for it: what can't be read is asked for again.</summary>
internal sealed class SitemapCache(
    IDocumentStore store, IBlobStore blobs, IOptionsMonitor<PageCacheOptions> options, TimeProvider time,
    NetworkClock clock, ILogger<SitemapCache> logger)
{
    // Packed. Fifty thousand addresses of a common length take a half of it
    private const int MostBytes = 2_000_000;

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(2);

    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    public async Task<SitemapFile?> FindAsync(Uri file, SitemapCaching caching, CancellationToken cancellationToken)
    {
        if (caching is not SitemapCaching.ReadAndWrite || !options.CurrentValue.Enabled) return null;

        using var limit = new Deadline(Limit, clock, cancellationToken);

        try
        {
            return await ReadAsync(file, limit.Token);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "The sitemap cache can't be read");
            return null;
        }
    }

    /// <summary>Keeps a sitemap of a common size that was read to its end.</summary>
    public async Task StoreAsync(
        Uri file, FetchedPage page, SitemapFile content, SitemapCaching caching, CancellationToken cancellationToken)
    {
        var isWorthKeeping = content is { IsWhole: true, IsEmpty: false };
        if (!isWorthKeeping || caching is SitemapCaching.Off || !options.CurrentValue.Enabled) return;

        var body = Packed(page.Body);
        if (body.Length > MostBytes) return;

        using var limit = new Deadline(Limit, clock, cancellationToken);

        try
        {
            await SaveAsync(file, page.FinalUrl, body, limit.Token);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "A sitemap can't be written to the cache");
        }
    }

    private async Task<SitemapFile?> ReadAsync(Uri file, CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        var entry = await session.LoadAsync<SitemapEntry>(IdOf(file), cancellationToken);
        if (entry is null || entry.ExpiresAt <= time.GetUtcNow()) return null;

        await using var blob = await blobs.OpenAsync(entry.BodyBlob, cancellationToken);
        if (blob is null) return null;

        var body = new byte[blob.Size];
        await blob.Content.ReadExactlyAsync(body, cancellationToken);

        return SitemapParser.Parse(body, entry.FinalUrl);
    }

    // A map without the cache writes each file anew, and the body before goes with its entry
    private async Task SaveAsync(Uri file, Uri finalUrl, byte[] packed, CancellationToken cancellationToken)
    {
        var expiresAt = time.GetUtcNow() + Lifetime;
        using var body = new MemoryStream(packed, writable: false);
        await using var session = store.LightweightSession();
        var replaced = await session.LoadAsync<SitemapEntry>(IdOf(file), cancellationToken);
        if (replaced is not null) await blobs.DeleteAsync(session, replaced.BodyBlob, cancellationToken);

        var token = await blobs.SaveAsync(session, body, "application/gzip", expiresAt, cancellationToken);

        session.Store(new SitemapEntry
        {
            Id = IdOf(file),
            FinalUrl = finalUrl,
            BodyBlob = token,
            ExpiresAt = expiresAt
        });

        await session.SaveChangesAsync(cancellationToken);
    }

    // The parser reads a packed file as well
    private static byte[] Packed(byte[] body)
    {
        if (body is [0x1F, 0x8B, ..]) return body;

        using var target = new MemoryStream();
        using (var gzip = new GZipStream(target, CompressionLevel.Fastest, leaveOpen: true))
        {
            gzip.Write(body);
        }

        return target.ToArray();
    }

    private static string IdOf(Uri file)
    {
        var address = Encoding.UTF8.GetBytes(file.AbsoluteUri);

        return Convert.ToHexStringLower(SHA256.HashData(address));
    }
}
