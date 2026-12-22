using Flint.Features.Proxies;
using Flint.Features.Proxies.Checking;
using Flint.Features.Proxies.Importing;
using Flint.Infrastructure.Callers;

namespace Flint.Tests.Features.Proxies.Pages.Support;

// Holds what a test puts in it, notes what the page asks, and fails or waits when told
public sealed class StubProxies : IProxyAdministration
{
    public List<ProxyState> States { get; } = [];

    public List<string> Asked { get; } = [];

    public List<ProxyDetails> Saved { get; } = [];

    // Which proxy each switch and removal was for
    public List<Guid> Targets { get; } = [];

    public ProxyList? Imported { get; private set; }

    public Exception? Failure { get; set; }

    public Task? Held { get; set; }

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

        ProxyRules.Check(ProxyRules.Normalize(proxy));
        Saved.Add(proxy);

        return Guid.CreateVersion7(DateTimeOffset.UnixEpoch);
    }

    public Task<ProxyImport> PreviewAsync(ProxyList list, CancellationToken cancellationToken) =>
        Task.FromResult(ProxyImport.Of(list, new HashSet<string>()));

    public Task<ProxyImport> ImportAsync(ProxyList list, Caller by, CancellationToken cancellationToken)
    {
        Note("import", by);
        Imported = list;

        return Task.FromResult(ProxyImport.Of(list, new HashSet<string>()));
    }

    public Task ChangeAsync(Guid id, ProxyDetails proxy, Caller by, CancellationToken cancellationToken)
    {
        Note("change", by);
        Saved.Add(proxy);

        return Task.CompletedTask;
    }

    public Task EnableAsync(Guid id, Caller by, CancellationToken cancellationToken) => Done("enable", id, by);

    public Task DisableAsync(Guid id, Caller by, CancellationToken cancellationToken) => Done("disable", id, by);

    public Task RemoveAsync(Guid id, Caller by, CancellationToken cancellationToken)
    {
        Note("remove", by);
        Targets.Add(id);
        States.RemoveAll(state => state.Proxy.Id == id);

        return Task.CompletedTask;
    }

    public Task<ProxyTest> TestAsync(Guid id, CancellationToken cancellationToken)
    {
        Asked.Add("test");

        return Task.FromResult(Outcome);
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
