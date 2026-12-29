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

    public HttpEgress Rent(Egress egress, bool skipTls)
    {
        var key = KeyOf(egress, skipTls);

        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (!_senders.TryGetValue(key, out var pooled))
            {
                pooled = CreateSender(key, ConnectionLifetime);
                _senders[key] = pooled;
            }

            pooled.Users++;

            return new HttpEgress(pooled.Sender, pooled.Traffic, () => Return(pooled));
        }
    }

    // For one request, whose connection no other gets to use and which closes with the answer
    public HttpEgress RentAlone(Egress egress, bool skipTls)
    {
        var own = CreateSender(KeyOf(egress, skipTls), TimeSpan.Zero);

        return new HttpEgress(own.Sender, own.Traffic, own.Sender.Dispose);
    }

    private HttpEgressKey KeyOf(Egress egress, bool skipTls) =>
        new(egress, skipTls, TimeSpan.FromSeconds(_options.CurrentValue.ConnectTimeoutSeconds));

    private PooledSender CreateSender(HttpEgressKey key, TimeSpan lifetime)
    {
        var traffic = new SiteTraffic(key.Egress.Proxy);

        return new PooledSender(new HttpMessageInvoker(CreateHandler(key, lifetime, traffic)), traffic);
    }

    private SocketsHttpHandler CreateHandler(HttpEgressKey key, TimeSpan lifetime, SiteTraffic traffic)
    {
        var handler = new SocketsHttpHandler
        {
            UseCookies = false,
            AllowAutoRedirect = false,

            // Dialing keeps the limit itself, step by step, and the handshake comes on top
            ConnectTimeout = key.ConnectTimeout * ConnectSteps,

            PooledConnectionLifetime = lifetime,
            AutomaticDecompression = DecompressionMethods.All,

            // A trace header would tell every site that Crawlstone asks
            ActivityHeadersPropagator = null,

            // Sites write their redirects in UTF-8, whatever the standard says
            ResponseHeaderEncodingSelector = (name, _) => name == "Location" ? Encoding.UTF8 : Encoding.Latin1
        };

        if (key.SkipTls) handler.SslOptions.RemoteCertificateValidationCallback = (_, _, _, _) => true;

        Route(handler, key, traffic);

        return handler;
    }

    private void Route(SocketsHttpHandler handler, HttpEgressKey key, SiteTraffic traffic)
    {
        var egress = key.Egress;

        // Without a proxy of its own the handler would take the environment's
        handler.UseProxy = egress.Proxy is not null;

        if (egress.Proxy is not { } proxy)
        {
            handler.ConnectCallback = async (context, ct) =>
            {
                DialMark.Dialed(context.InitialRequestMessage);
                return await _network.DialSiteAsync(context.DnsEndPoint, ct);
            };
            return;
        }

        handler.Proxy = new PoolWebProxy(proxy);
        handler.ConnectCallback = async (context, ct) =>
        {
            var url = context.InitialRequestMessage.RequestUri!;
            var moved = traffic.Of(url);

            return proxy.Carries(url)
                ? await _network.DialProxyAsync(proxy, ct, traffic: moved)
                : await _network.DialAsync(context.DnsEndPoint, egress, ct, traffic: moved);
        };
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
