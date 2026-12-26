using System.Net;
using System.Text;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Fetch.Http;

// One handler per way out, kept while used and closed after ten idle minutes
internal sealed class HttpEgressPool : IDisposable
{
    private static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(10);

    private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(1);

    // Short enough that a changed DNS answer applies
    private static readonly TimeSpan ConnectionLifetime = TimeSpan.FromMinutes(2);

    // The proxy, its tunnel and the handshake with the site
    private const int ConnectSteps = 3;

    private readonly Lock _lock = new();

    private readonly Dictionary<HttpEgressKey, PooledSender> _senders = [];

    private readonly NetworkClock _clock;

    private readonly EgressNetwork _network;

    private readonly IOptionsMonitor<FetchingOptions> _options;

    private readonly ITimer _sweep;

    private bool _disposed;

    public HttpEgressPool(EgressNetwork network, NetworkClock clock, IOptionsMonitor<FetchingOptions> options)
    {
        _clock = clock;
        _network = network;
        _options = options;
        _sweep = clock.Provider.CreateTimer(_ => CloseIdle(), null, SweepInterval, SweepInterval);
    }

    public int Count
    {
        get
        {
            lock (_lock) return _senders.Count;
        }
    }

    // A way out, which takes a new connection for each request when it `isSingleUse`
    public HttpEgress Rent(Egress egress, bool skipTls, bool isSingleUse = false)
    {
        var timeout = TimeSpan.FromSeconds(_options.CurrentValue.ConnectTimeoutSeconds);
        var key = new HttpEgressKey(egress, skipTls, isSingleUse, timeout);

        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (!_senders.TryGetValue(key, out var pooled))
            {
                pooled = new PooledSender(new HttpMessageInvoker(CreateHandler(key)));
                _senders[key] = pooled;
            }

            pooled.Users++;

            return new HttpEgress(pooled.Sender, () => Return(pooled));
        }
    }

    private SocketsHttpHandler CreateHandler(HttpEgressKey key)
    {
        var handler = new SocketsHttpHandler
        {
            UseCookies = false,
            AllowAutoRedirect = false,

            // Dialing keeps the limit itself, step by step, and the handshake comes on top
            ConnectTimeout = key.ConnectTimeout * ConnectSteps,

            PooledConnectionLifetime = key.IsSingleUse ? TimeSpan.Zero : ConnectionLifetime,
            AutomaticDecompression = DecompressionMethods.All,

            // A trace header would tell every site that Crawlstone asks
            ActivityHeadersPropagator = null,

            // Sites write their redirects in UTF-8, whatever the standard says
            ResponseHeaderEncodingSelector = (name, _) => name == "Location" ? Encoding.UTF8 : Encoding.Latin1
        };

        if (key.SkipTls) handler.SslOptions.RemoteCertificateValidationCallback = (_, _, _, _) => true;

        Route(handler, key);

        return handler;
    }

    private void Route(SocketsHttpHandler handler, HttpEgressKey key)
    {
        var egress = key.Egress;

        // Without a proxy of its own the handler would take the environment's
        handler.UseProxy = egress.Proxy is not null;

        if (egress.Proxy is not { } proxy)
        {
            handler.ConnectCallback = async (context, ct) => await _network.DialSiteAsync(context.DnsEndPoint, ct);
            return;
        }

        handler.Proxy = new PoolWebProxy(proxy);
        handler.ConnectCallback = async (context, ct) => proxy.Carries(context.InitialRequestMessage.RequestUri!)
            ? await _network.DialProxyAsync(proxy, ct)
            : await _network.DialAsync(context.DnsEndPoint, egress, ct);
    }

    private void Return(PooledSender pooled)
    {
        lock (_lock)
        {
            pooled.Users--;
            pooled.LastUsed = _clock.Now;
        }
    }

    private void CloseIdle()
    {
        lock (_lock)
        {
            var idle = _senders
                .Where(entry => entry.Value.Users == 0 && _clock.Since(entry.Value.LastUsed) >= IdleLimit)
                .ToList();

            foreach (var (key, pooled) in idle)
            {
                _senders.Remove(key);
                pooled.Sender.Dispose();
            }
        }
    }

    public void Dispose()
    {
        _sweep.Dispose();

        lock (_lock)
        {
            _disposed = true;
            foreach (var pooled in _senders.Values)
            {
                pooled.Sender.Dispose();
            }

            _senders.Clear();
        }
    }
}
