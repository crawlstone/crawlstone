using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using Crawlstone.Engine.Fetch.Addresses;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Proxies;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Fetch.Http;

// Opens every connection of a fetch, and only to what the guard let through
internal sealed class EgressNetwork(
    AddressGuard guard, NetworkClock clock, IOptions<EgressOptions> egressOptions,
    IOptionsMonitor<FetchingOptions> options, ProxyTestability testability)
{
    private const string Socks5 = "socks5";

    private const int SecurePort = 443;

    private readonly ProxyContacts _contacts = new(clock, testability);

    private readonly Uri? _systemProxy = egressOptions.Value.SystemProxyAddress;

    // Refuses a URL before anything is asked of its host
    public async Task EnsureAllowedAsync(Uri url, Egress egress, CancellationToken cancellationToken)
    {
        if (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps)
            throw new CrawlstoneException(
                new CrawlstoneError(ErrorCode.BlockedAddress, "Only http and https URLs are fetched"));

        if (_systemProxy is null && egress.Proxy is null)
            await guard.ResolveAsync(url.IdnHost, url.Port, cancellationToken);
        else
            await EnsureProxiedAsync(url.IdnHost, url.Port, egress.Proxy, cancellationToken);
    }

    // With a system proxy as the only way out, Crawlstone may have no DNS to know a name from
    private Task EnsureProxiedAsync(
        string host, int port, EgressProxy? proxy, CancellationToken cancellationToken) =>
        guard.EnsureProxiedAsync(
            host, port, cancellationToken, mustBeKnown: _systemProxy is null && proxy is { MayBePrivate: true });

    // Each step gets the connect timeout or limit of its own, so it shows whether proxy or site did not answer
    public async Task<Stream> DialAsync(
        DnsEndPoint site, Egress egress, CancellationToken cancellationToken, TimeSpan? limit = null,
        ProxyTraffic? traffic = null)
    {
        if (egress.Proxy is not { } proxy) return await DialSiteAsync(site, cancellationToken, limit);

        await EnsureProxiedAsync(site.Host, site.Port, proxy, cancellationToken);
        var stream = await DialProxyAsync(proxy, cancellationToken, limit, traffic);

        try
        {
            var tunnel = await WithinLimitAsync(
                ct => OpenTunnelAsync(stream, proxy.Address, proxy.Credentials, site, ct), limit, cancellationToken);

            _contacts.Note(proxy, isLetIn: true);

            return tunnel;
        }
        catch (CrawlstoneException exception)
        {
            throw _contacts.Judge(proxy, isLetIn: true, exception);
        }
        catch (IOException exception)
        {
            throw _contacts.Judge(proxy, isLetIn: true, HttpTunnel.BrokenOff(exception));
        }
        catch (TimeoutException exception)
        {
            throw HttpTunnel.Refused($"The proxy opened no connection to {site.Host}", exception);
        }
    }

    // What keeps a connection to a site from opening, or null when it opened
    public async Task<CrawlstoneException?> FindFailureAsync(
        DnsEndPoint site, Egress egress, CancellationToken cancellationToken, TimeSpan? limit = null,
        ProxyTraffic? traffic = null)
    {
        try
        {
            await using var stream = await DialAsync(site, egress, cancellationToken, limit, traffic);
            return null;
        }
        catch (CrawlstoneException failure)
        {
            return failure;
        }
    }

    // Tries port 443, for a proxy that refuses others: the site may not listen there, so only the proxy's word counts
    public Task<CrawlstoneException?> FindSecureFailureAsync(
        string host, Egress egress, TimeSpan limit, CancellationToken cancellationToken,
        ProxyTraffic? traffic = null) =>
        FindFailureAsync(new DnsEndPoint(host, SecurePort), egress, cancellationToken, limit, traffic);

    // A connection to a site: to an address just checked, or through the system proxy
    public Task<Stream> DialSiteAsync(
        DnsEndPoint site, CancellationToken cancellationToken, TimeSpan? limit = null) =>
        WithinLimitAsync(ct => ConnectToSiteAsync(site, ct), limit, cancellationToken);

    private async Task<Stream> ConnectToSiteAsync(DnsEndPoint site, CancellationToken cancellationToken)
    {
        if (_systemProxy is not null)
        {
            await guard.EnsureProxiedAsync(site.Host, site.Port, cancellationToken);
            return await DialThroughAsync(_systemProxy, site, cancellationToken);
        }

        var addresses = await guard.ResolveAsync(site.Host, site.Port, cancellationToken);

        return await ConnectAsync(addresses, site.Port, cancellationToken);
    }

    // Notes that the proxy took a request and brought an answer, which tells as much as a tunnel
    public void NoteCarried(EgressProxy proxy) => _contacts.Note(proxy, isLetIn: true);

    // A pool proxy may be private only where the owner said so; a public one is reached through the system proxy too
    public async Task<Stream> DialProxyAsync(
        EgressProxy proxy, CancellationToken cancellationToken, TimeSpan? limit = null, ProxyTraffic? traffic = null)
    {
        try
        {
            var stream = await ReachProxyAsync(proxy, limit, cancellationToken);
            _contacts.Note(proxy, isLetIn: false);

            return traffic is null
                ? stream
                : new MeteredStream(stream, traffic);
        }
        catch (CrawlstoneException exception)
        {
            throw _contacts.Judge(proxy, isLetIn: false, exception);
        }
    }

    // False says nothing: a proxy may only be too busy to ask
    public async Task<bool> AsksForPasswordAsync(
        EgressProxy proxy, ProxyTraffic traffic, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await DialProxyAsync(proxy, cancellationToken, traffic: traffic);

            return await WithinLimitAsync(
                ct => HttpTunnel.AsksForPasswordAsync(stream, proxy.Credentials, ct), limit: null, cancellationToken);
        }
        catch (Exception exception) when (exception is CrawlstoneException or IOException or TimeoutException)
        {
            return false;
        }
    }

    // The failure of a proxy that wants another password than its own, or one it does not have
    public CrawlstoneException RefusalOf(EgressProxy proxy) =>
        _contacts.Judge(proxy, isLetIn: true, HttpTunnel.WrongPassword());

    private async Task<Stream> ReachProxyAsync(
        EgressProxy proxy, TimeSpan? limit, CancellationToken cancellationToken)
    {
        try
        {
            return await WithinLimitAsync(ct => ConnectToProxyAsync(proxy, ct), limit, cancellationToken);
        }
        catch (CrawlstoneException exception) when (exception.Error.Code is ErrorCode.BlockedAddress)
        {
            throw Unreachable("The proxy's address is off limits: it is private or Crawlstone's own", exception);
        }
        catch (TimeoutException exception)
        {
            throw Unreachable("The proxy did not accept a connection in time", exception);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw Unreachable("The proxy refused the connection or can't be reached", exception);
        }
    }

    private async Task<Stream> ConnectToProxyAsync(EgressProxy proxy, CancellationToken cancellationToken)
    {
        var (host, port) = (proxy.Address.IdnHost, proxy.Address.Port);
        var addresses = await guard.ResolveProxyAsync(host, proxy.MayBePrivate, cancellationToken);
        if (_systemProxy is not null && addresses.All(guard.IsOpen))
            return await DialThroughAsync(_systemProxy, new DnsEndPoint(host, port), cancellationToken);

        return addresses.Count > 0
            ? await ConnectAsync(addresses, port, cancellationToken)
            : throw new SocketException((int)SocketError.HostNotFound);
    }

    private static CrawlstoneException Unreachable(string message, Exception cause) =>
        new(
            new CrawlstoneError(ErrorCode.ConnectionFailed, message),
            new ProxyFaultException(ProxyFault.Unreachable, message, cause));

    private async Task<T> WithinLimitAsync<T>(
        Func<CancellationToken, Task<T>> dial, TimeSpan? limit, CancellationToken cancellationToken)
    {
        var connectTimeout = TimeSpan.FromSeconds(options.CurrentValue.ConnectTimeoutSeconds);
        using var timeout = new CancellationTokenSource(limit ?? connectTimeout, clock.Provider);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellationToken);

        try
        {
            return await dial(either.Token);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(exception.Message, exception);
        }
    }

    private static async Task<Stream> DialThroughAsync(
        Uri systemProxy, DnsEndPoint target, CancellationToken cancellationToken)
    {
        var stream = await ConnectAsync(systemProxy.IdnHost, systemProxy.Port, cancellationToken);

        return await OpenTunnelAsync(stream, systemProxy, CredentialsOf(systemProxy), target, cancellationToken);
    }

    // Takes the connection over and closes it when the proxy opens no tunnel
    private static async Task<Stream> OpenTunnelAsync(
        Stream stream, Uri proxy, NetworkCredential? credentials, DnsEndPoint target,
        CancellationToken cancellationToken)
    {
        try
        {
            if (proxy.Scheme == Uri.UriSchemeHttps)
                stream = await SecureAsync(stream, proxy.IdnHost, cancellationToken);

            if (proxy.Scheme == Socks5)
                await SocksTunnel.OpenAsync(stream, target, credentials, cancellationToken);
            else
                await HttpTunnel.OpenAsync(stream, target, credentials, cancellationToken);

            return stream is SslStream
                ? new TunnelStream(stream)
                : stream;
        }
        catch
        {
            await stream.DisposeAsync();
            throw;
        }
    }

    private static async Task<Stream> SecureAsync(Stream stream, string host, CancellationToken cancellationToken)
    {
        var secure = new SslStream(stream);
        var authentication = new SslClientAuthenticationOptions
        {
            TargetHost = host
        };

        try
        {
            await secure.AuthenticateAsClientAsync(authentication, cancellationToken);
            return secure;
        }
        catch (Exception exception) when (exception is AuthenticationException or IOException)
        {
            await secure.DisposeAsync();
            throw Unreachable("No secure connection to the proxy: its certificate or TLS setup was refused", exception);
        }
        catch
        {
            await secure.DisposeAsync();
            throw;
        }
    }

    private static NetworkCredential? CredentialsOf(Uri proxy)
    {
        if (proxy.UserInfo.Length == 0) return null;

        var parts = proxy.UserInfo.Split(':', 2);

        return new NetworkCredential(
            Uri.UnescapeDataString(parts[0]), parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : "");
    }

    private static async Task<Stream> ConnectAsync(string host, int port, CancellationToken cancellationToken)
    {
        var addresses = IPAddress.TryParse(host, out var literal)
            ? [literal]
            : await Dns.GetHostAddressesAsync(host, cancellationToken);

        return await ConnectAsync(addresses, port, cancellationToken);
    }

    // IPv4 first: a container often has no IPv6 route, and a dead one would use up the connect timeout
    private static async Task<Stream> ConnectAsync(
        IReadOnlyList<IPAddress> addresses, int port, CancellationToken cancellationToken)
    {
        var ordered = addresses
            .OrderBy(address => address.AddressFamily is AddressFamily.InterNetwork ? 0 : 1)
            .ToArray();

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp)
        {
            NoDelay = true
        };

        try
        {
            await socket.ConnectAsync(ordered, port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
