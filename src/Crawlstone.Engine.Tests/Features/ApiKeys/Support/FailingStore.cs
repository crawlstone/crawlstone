using System.Reflection;
using Marten;
using Marten.Services;

namespace Crawlstone.Engine.Tests.Features.ApiKeys.Support;

// A store whose saves fail, as when the connection breaks off, right before or right after the commit
public class FailingStore : DispatchProxy
{
    private IDocumentStore _store = null!;

    private bool _afterCommit;

    public static IDocumentStore Of(IDocumentStore store, bool afterCommit)
    {
        var proxy = Create<IDocumentStore, FailingStore>();
        var failing = (FailingStore)(object)proxy;
        (failing._store, failing._afterCommit) = (store, afterCommit);

        return proxy;
    }

    protected override object? Invoke(MethodInfo? method, object?[]? arguments)
    {
        var result = method!.Invoke(_store, arguments);
        if (result is IDocumentSession session) session.Listeners.Add(new Failure(_afterCommit));

        return result;
    }

    private sealed class Failure(bool afterCommit) : DocumentSessionListenerBase
    {
        public override Task BeforeSaveChangesAsync(IDocumentSession session, CancellationToken token) =>
            afterCommit ? Task.CompletedTask : throw new IOException("The connection broke off");

        public override Task AfterCommitAsync(IDocumentSession session, IChangeSet commit, CancellationToken token) =>
            afterCommit ? throw new IOException("The connection broke off") : Task.CompletedTask;
    }
}
