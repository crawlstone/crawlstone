using System.Collections.Concurrent;
using Crawlstone.Engine.Jobs.Projections;
using Marten;
using Marten.Services;

namespace Crawlstone.Engine.Tests.Jobs.Support;

// Has the next save of a job's change go wrong in ways only the database can cause
public sealed class BrokenSaves : DocumentSessionListenerBase
{
    private readonly ConcurrentDictionary<Guid, TaskCompletionSource> _unanswered = new();

    private readonly ConcurrentDictionary<Guid, string> _refused = new();

    // The connection breaks after the commit, before anybody hears of it; the result ends then
    public Task LoseAnswerOf(Guid jobId)
    {
        var lost = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _unanswered[jobId] = lost;

        return lost.Task;
    }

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

    public override Task AfterCommitAsync(IDocumentSession session, IChangeSet commit, CancellationToken token)
    {
        var progress = commit.Updated
            .OfType<JobProgress>()
            .FirstOrDefault();

        if (progress is null || !_unanswered.TryRemove(progress.Id, out var lost)) return Task.CompletedTask;

        lost.SetResult();
        throw new IOException("The connection broke.");
    }
}
