using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Fetch.Gateway;

// One browser context's password for the gateway; disposing ends it and every connection still open
internal sealed class GatewaySession : IDisposable
{
    public const string User = "crawlstone";

    // More than Chrome opens to a proxy, web sockets aside
    private const int MostConnections = 64;

    public const long MostBytes = 200L * 1024 * 1024;

    // Never disposed: a connection that just starts still asks for its token
    private readonly CancellationTokenSource _ending = new();

    // The last failure per host and port; one that worked since has none
    private readonly ConcurrentDictionary<string, CrawlstoneException> _failures = new();

    private readonly ConcurrentDictionary<Tunnel, byte> _tunnels = new();

    private readonly Action<GatewaySession> _onDisposed;

    private int _connections;

    private long _bytes;

    public GatewaySession(Egress egress, ProxyTraffic traffic, Action<GatewaySession> onDisposed)
    {
        Egress = egress;
        Traffic = traffic;
        _onDisposed = onDisposed;
        Password = RandomNumberGenerator.GetHexString(64, lowercase: true);

        var pair = Encoding.ASCII.GetBytes($"{User}:{Password}");
        Authorization = $"Basic {Convert.ToBase64String(pair)}";
    }

    public Egress Egress { get; }

    public ProxyTraffic Traffic { get; }

    public string Password { get; }

    // The header a request of this session carries
    public string Authorization { get; }

    public CancellationToken Ended => _ending.Token;

    public int Connections => Volatile.Read(ref _connections);

    public bool HasUsedUp => Interlocked.Read(ref _bytes) > MostBytes;

    // Counts a connection in, and out again when disposed; null when there are too many
    public IDisposable? TryEnter()
    {
        if (HasUsedUp) return null;
        if (Interlocked.Increment(ref _connections) <= MostConnections) return new Place(this);

        Interlocked.Decrement(ref _connections);
        return null;
    }

    // Counts a tunnel to the target among those `Renew` ends, until it is disposed
    public IDisposable Add(Uri target, Action end)
    {
        var tunnel = new Tunnel(this, target.Authority, end);
        _tunnels[tunnel] = 0;

        return tunnel;
    }

    // Ends tunnels to the host: Chrome resends a request, forms too, when a reused one breaks without an answer
    public void Renew(Uri url)
    {
        var authority = AuthorityOf(url);

        foreach (var tunnel in _tunnels.Keys.Where(tunnel => tunnel.Authority == authority))
        {
            tunnel.End();
        }
    }

    // Ends the session's connections once it moved more than a page may
    public void Count(int bytes)
    {
        if (Interlocked.Add(ref _bytes, bytes) > MostBytes) _ending.Cancel();
    }

    public void Record(Uri target, CrawlstoneException? failure)
    {
        if (failure is null)
            _failures.TryRemove(target.Authority, out _);
        else
            _failures[target.Authority] = failure;
    }

    // Why the last connection to the URL's host did not come about, or null
    public CrawlstoneException? FailureAt(Uri url) => _failures.GetValueOrDefault(AuthorityOf(url));

    // As the gateway sees it, which knows no https
    private static string AuthorityOf(Uri url) =>
        new UriBuilder(Uri.UriSchemeHttp, url.IdnHost, url.Port).Uri.Authority;

    public void Dispose()
    {
        _onDisposed(this);
        _ending.Cancel();
    }

    private sealed class Tunnel(GatewaySession session, string authority, Action end) : IDisposable
    {
        public string Authority => authority;

        public void End() => end();

        public void Dispose() => session._tunnels.TryRemove(this, out _);
    }

    private sealed class Place(GatewaySession session) : IDisposable
    {
        public void Dispose() => Interlocked.Decrement(ref session._connections);
    }
}
