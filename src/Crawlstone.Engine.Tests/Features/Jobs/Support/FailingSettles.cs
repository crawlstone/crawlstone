using System.Collections.Concurrent;
using Crawlstone.Engine.Features.Jobs.Webhooks;
using Marten;

namespace Crawlstone.Engine.Tests.Features.Jobs.Support;

// Has the database refuse what came of a job's deliveries, as often as told
public sealed class FailingSettles : DocumentSessionListenerBase
{
    private readonly ConcurrentDictionary<Guid, int> _left = new();

    public void Fail(Guid jobId, int times) => _left[jobId] = times;

    public override Task BeforeSaveChangesAsync(IDocumentSession session, CancellationToken token)
    {
        var settled = session.PendingChanges
            .UpdatesFor<WebhookDelivery>()
            .FirstOrDefault(delivery => delivery.Tries > 0);

        return settled is not null && IsRefused(settled.JobId)
            ? throw new IOException("The database is away.")
            : Task.CompletedTask;
    }

    private bool IsRefused(Guid jobId) =>
        _left.ContainsKey(jobId) && _left.AddOrUpdate(jobId, 0, (_, left) => left - 1) >= 0;
}
