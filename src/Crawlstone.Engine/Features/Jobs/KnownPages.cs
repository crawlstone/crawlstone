using Crawlstone.Engine.Features.Jobs.Requests;
using Marten;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>The pages a batch has already.</summary>
internal sealed class KnownPages(IQuerySession session, Guid jobId)
{
    private const int KeysAtOnce = 1_000;

    /// <summary>The keys of those among these addresses.</summary>
    public async Task<HashSet<string>> FindAsync(
        IReadOnlyList<JobAddress> pages, CancellationToken cancellationToken)
    {
        var known = new HashSet<string>(StringComparer.Ordinal);

        foreach (var part in pages.Chunk(KeysAtOnce))
        {
            string[] keys = [.. part.Select(page => page.Key)];
            var found = await session
                .Query<JobPage>()
                .Where(page => page.JobId == jobId && page.UrlKey.IsOneOf(keys))
                .Select(page => page.UrlKey)
                .ToListAsync(cancellationToken);

            known.UnionWith(found);
        }

        return known;
    }
}
