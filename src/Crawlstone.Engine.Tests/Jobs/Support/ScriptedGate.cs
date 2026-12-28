using System.Collections.Concurrent;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;

namespace Crawlstone.Engine.Tests.Jobs.Support;

// Refuses the callers a test names, so the other tests of the host go on
public sealed class ScriptedGate : IJobGate
{
    private readonly ConcurrentDictionary<string, bool> _closed = new();

    public void Close(string callerName) => _closed[callerName] = true;

    public void Open(string callerName) => _closed.TryRemove(callerName, out _);

    public Task EnsureAllowedAsync(Caller caller, CancellationToken cancellationToken) =>
        _closed.ContainsKey(caller.Name)
            ? throw new CrawlstoneException(new CrawlstoneError(ErrorCode.PaymentRequired, "Not paid for."))
            : Task.CompletedTask;
}
