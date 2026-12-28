using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Proxies.Checks;
using Crawlstone.Engine.Proxies.Imports;
using Crawlstone.Engine.Proxies.ValueObjects;

namespace Crawlstone.Tests.Components.Proxies.Support;

// Holds what a test puts in it, notes what the page asks, and fails or waits when told
public sealed class StubProxies : IProxyAdministration
{
    private static readonly ProxyDetailsValidator Rules = new();

    private readonly TaskCompletionSource _previewing = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public List<ProxyState> States { get; } = [];

    public List<string> Asked { get; } = [];

    public List<ProxyDetails> Saved { get; } = [];

    // Which proxy each switch and removal was for
    public List<Guid> Targets { get; } = [];

    // Ends once a preview was asked for
    public Task Previewing => _previewing.Task;

    public ProxyList? Imported { get; private set; }

    public Exception? Failure { get; set; }

    public Task? Held { get; set; }

    // What somebody else made of the proxy that is changed
    public ProxyEndpoint? Theirs { get; set; }

    // Awaited by a preview, an import, a change, a removal and a test, once each has noted what it was asked
    public Task? HeldAnswer { get; set; }

    public ProxyTest Outcome { get; set; } = new(ProxyTestOutcome.Passed, "It passed", TimeSpan.FromSeconds(1));

    public async Task<IReadOnlyList<ProxyState>> ListAsync(CancellationToken cancellationToken)
    {
        if (Held is not null) await Held;
        if (Failure is not null) throw Failure;

        return [.. States];
    }

    public async Task<Guid> AddAsync(ProxyDetails proxy, Caller by, CancellationToken cancellationToken)
    {
        Note("add", by);
        if (Held is not null) await Held;

        Rules.ValidateOrRefuse(ProxyRules.Normalize(proxy));
        Saved.Add(proxy);

        return Guid.CreateVersion7(DateTimeOffset.UnixEpoch);
    }

    public async Task<ProxyImport> PreviewAsync(ProxyList list, CancellationToken cancellationToken)
    {
        var held = HeldAnswer;
        _previewing.TrySetResult();
        if (held is not null) await held;

        return ProxyImport.Of(list, new HashSet<string>());
    }

    public async Task<ProxyImport> ImportAsync(ProxyList list, Caller by, CancellationToken cancellationToken)
    {
        Note("import", by);
        Imported = list;
        if (HeldAnswer is not null) await HeldAnswer;

        return ProxyImport.Of(list, new HashSet<string>());
    }

    public async Task<ProxyEndpoint?> ChangeAsync(
        ProxyEndpoint seen, ProxyDetails proxy, Caller by, CancellationToken cancellationToken)
    {
        Note("change", by);
        if (HeldAnswer is not null) await HeldAnswer;

        if (Theirs is not null && !Theirs.HasFieldsOf(seen)) return Theirs;

        Saved.Add(proxy);
        return null;
    }

    public Task EnableAsync(Guid id, Caller by, CancellationToken cancellationToken) => Done("enable", id, by);

    public Task DisableAsync(Guid id, Caller by, CancellationToken cancellationToken) => Done("disable", id, by);

    public async Task RemoveAsync(Guid id, Caller by, CancellationToken cancellationToken)
    {
        Note("remove", by);
        Targets.Add(id);
        if (HeldAnswer is not null) await HeldAnswer;

        States.RemoveAll(state => state.Proxy.Id == id);
    }

    public async Task<ProxyTest> TestAsync(Guid id, CancellationToken cancellationToken)
    {
        Asked.Add("test");
        if (HeldAnswer is not null) await HeldAnswer;
        if (Failure is not null) throw Failure;

        return Outcome;
    }

    private Task Done(string what, Guid id, Caller by)
    {
        Note(what, by);
        Targets.Add(id);
        return Task.CompletedTask;
    }

    private void Note(string what, Caller by)
    {
        if (Failure is not null) throw Failure;

        Asked.Add($"{what} by {by.Name}");
    }
}
