using Crawlstone.Engine.Features.Fetching;
using Marten;
using Marten.Patching;

namespace Crawlstone.Engine.Features.Jobs.Running;

/// <summary>
/// Counts how often a page was begun and came to no end, which only an instance that died over it leaves behind.
/// </summary>
internal sealed class PageStarts(IDocumentStore store, NetworkClock clock, ILogger<PageStarts> logger)
{
    // A page that takes Crawlstone down each time must not do it for good
    public const int Most = 3;

    private static readonly TimeSpan LongestUndo = TimeSpan.FromSeconds(2);

    public Task CountAsync(Guid pageId, CancellationToken cancellationToken) => AddAsync(pageId, 1, cancellationToken);

    /// <summary>For a page that ended without a result but in order, since the host stops for example.</summary>
    public async Task UndoAsync(Guid pageId)
    {
        using var limit = new Deadline(LongestUndo, clock, CancellationToken.None);

        try
        {
            await AddAsync(pageId, -1, limit.Token);
        }
        catch (Exception exception)
        {
            // Best effort: what went wrong before matters more, and one start too many is no harm
            logger.LogWarning(exception, "The page {PageId} keeps a start that it ended", pageId);
        }
    }

    private async Task AddAsync(Guid pageId, int change, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        session.Patch<JobPage>(pageId).Increment(page => page.Starts, change);
        await session.SaveChangesAsync(cancellationToken);
    }
}
