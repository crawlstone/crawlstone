using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Jobs.Pages;
using Marten;
using Marten.Patching;

namespace Crawlstone.Engine.Jobs.Runs;

// A mark says actions may have begun, from before the scrape until it is sure they did not, so none runs twice
internal sealed class PageActions(
    IDocumentStore store, JobChanges changes, NetworkClock clock, ILogger<PageActions> logger)
{
    private static readonly TimeSpan LongestUndo = TimeSpan.FromSeconds(2);

    // Whether the caller may run them; false when another one has the mark
    public async Task<bool> TryClaimAsync(Guid pageId, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        await changes.LockAsync(session, $"crawlstone_job_page:{pageId}", cancellationToken);

        var page = await session.LoadAsync<JobPage>(pageId, cancellationToken);
        if (page is not { State: JobPageState.Dispatched, MayHaveActed: false }) return false;

        session.Patch<JobPage>(pageId).Set(marked => marked.MayHaveActed, true);
        await session.SaveChangesAsync(cancellationToken);

        return true;
    }

    // For a scrape that ended before its first action; false when the mark is still there
    public async Task<bool> ReleaseAsync(Guid pageId)
    {
        using var limit = new Deadline(LongestUndo, clock, CancellationToken.None);

        try
        {
            await using var session = store.LightweightSession();
            session.Patch<JobPage>(pageId).Set(page => page.MayHaveActed, false);
            await session.SaveChangesAsync(limit.Token);
            return true;
        }
        catch (Exception exception)
        {
            // Best effort: with the mark the page fails, which is better than a form that is sent twice
            logger.LogWarning(exception, "The page {PageId} keeps the mark of its actions", pageId);
            return false;
        }
    }
}
