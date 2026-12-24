using Marten;
using Marten.Services;

namespace Crawlstone.Engine.Tests.Features.ApiKeys.Support;

// Throws once a save is through, as Wolverine's listener does when its host is gone by then
public sealed class FailsOnceAfterSaving : DocumentSessionListenerBase
{
    private bool _failed;

    public override Task AfterCommitAsync(IDocumentSession session, IChangeSet commit, CancellationToken token)
    {
        if (_failed) return Task.CompletedTask;

        _failed = true;
        throw new ObjectDisposedException(nameof(IServiceProvider));
    }
}
