using Marten;
using Marten.Services;

namespace Crawlstone.Engine.Tests.Features.Jobs.Support;

// Whoever saves is given up just as the database has the change, as a cancel that crosses the commit
public sealed class CancelsAfterCommit(CancellationTokenSource saving) : DocumentSessionListenerBase
{
    public override async Task AfterCommitAsync(
        IDocumentSession session, IChangeSet commit, CancellationToken token)
    {
        await saving.CancelAsync();
        token.ThrowIfCancellationRequested();
    }
}
