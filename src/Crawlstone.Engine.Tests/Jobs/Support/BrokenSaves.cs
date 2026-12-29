using System.Collections.Concurrent;
using Crawlstone.Engine.Jobs.Projections;
using Marten;

namespace Crawlstone.Engine.Tests.Jobs.Support;

// Has the next save of a job's change go wrong in ways only the database can cause
public sealed class BrokenSaves : DocumentSessionListenerBase
{
    private readonly ConcurrentDictionary<Guid, string> _refused = new();

    // The procedure decides how often it refuses
    public void Refuse(Guid jobId, string procedure) => _refused[jobId] = procedure;

    public override Task BeforeSaveChangesAsync(IDocumentSession session, CancellationToken token)
    {
        var progress = session.PendingChanges
            .UpdatesFor<JobProgress>()
            .FirstOrDefault();

        if (progress is not null && _refused.TryRemove(progress.Id, out var procedure))
            session.QueueSqlCommand($"call {procedure}()");

        return Task.CompletedTask;
    }
}
