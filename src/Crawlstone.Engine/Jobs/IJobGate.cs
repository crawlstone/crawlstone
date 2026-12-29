using Crawlstone.Engine.Infrastructure.Security.Callers;

namespace Crawlstone.Engine.Jobs;

/// <summary>
/// A host's say on whether new work of a job may start. Without one, every job starts and every batch takes more
/// addresses.
/// </summary>
public interface IJobGate
{
    /// <summary>
    /// Refuses with a <c>CrawlstoneException</c>. It runs while the start holds its lock, so it must be quick.
    /// A start that costs before there is a job, as one with a prompt for a model, asks it before that as well.
    /// </summary>
    Task EnsureAllowedAsync(Caller caller, CancellationToken cancellationToken);
}
