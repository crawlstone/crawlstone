using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using Crawlstone.Engine.Features.Fetching.Addresses;
using Crawlstone.Engine.Features.Proxies.Checking;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>Opens every connection of a fetch, and only to what the guard let through.</summary>
internal sealed class EgressNetwork(
    AddressGuard guard, NetworkClock clock, IOptions<EgressOptions> egressOptions,
    IOptionsMonitor<FetchingOptions> options, ProxyTestability testability)
{
    private const string Socks5 = "socks5";

    private const int SecurePort = 443;

    private readonly ProxyContacts _contacts = new(clock, testability);

    private readonly Uri? _systemProxy = egressOptions.Value.SystemProxyAddress;

    /// <summary>Refuses a URL before anything is asked of its host.</summary>
    public async Task EnsureAllowedAsync(Uri url, Egress egress, CancellationToken cancellationToken)
    {
        if (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps)
            throw new CrawlstoneException(
                new CrawlstoneError(ErrorCode.BlockedAddress, "Only http and https URLs are fetched"));

        if (_systemProxy is null && egress.Proxy is null)
            await guard.ResolveAsync(url.IdnHost, url.Port, cancellationToken);
        else
            await guard.EnsureProxiedAsync(url.IdnHost, url.Port, cancellationToken);
    }

    /// <summary>
    /// A connection to a site as its egress says: the ways of `DialSiteAsync`, or through a proxy. Each step has the
    /// connect timeout, or the shorter `limit`, for itself, so it shows whether the proxy or the site did not answer.
    /// </summary>
    public async Task<Stream> DialAsync(
        DnsEndPoint site, Egress egress, CancellationToken cancellationToken, TimeSpan? limit = null)
    {
        if (egress.Proxy is not { } proxy) return await DialSiteAsync(site, cancellationToken, limit);

        await guard.EnsureProxiedAsync(site.Host, site.Port, cancellationToken);
        var stream = await DialProxyAsync(proxy, cancellationToken, limit);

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

    /// <summary>What keeps a connection to a site from opening, or null when it opened.</summary>
    public async Task<CrawlstoneException?> FindFailureAsync(
        DnsEndPoint site, Egress egress, CancellationToken cancellationToken, TimeSpan? limit = null)
    {
        try
        {
            await using var stream = await DialAsync(site, egress, cancellationToken, limit);
            return null;
        }
        catch (CrawlstoneException failure)
        {
            return failure;
        }
    }

    /// <summary>
    /// The same for the port of https, for a proxy with a rule against others. The site may have none there, so only
    /// what the proxy says of itself counts.
    /// </summary>
    public Task<CrawlstoneException?> FindSecureFailureAsync(
        string host, Egress egress, TimeSpan limit, CancellationToken cancellationToken) =>
        FindFailureAsync(new DnsEndPoint(host, SecurePort), egress, cancellationToken, limit);

    /// <summary>A connection to a site: to an address just checked, or through the system proxy.</summary>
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

    /// <summary>Notes that the proxy took a request and brought an answer, which tells as much as a tunnel.</summary>
    public void NoteCarried(EgressProxy proxy) => _contacts.Note(proxy, isLetIn: true);

    /// <summary>
    /// A connection to a proxy of the pool, which may be private only where the owner said so. One on the internet is
    /// reached through the system proxy as well.
    /// </summary>
    public async Task<Stream> DialProxyAsync(
        EgressProxy proxy, CancellationToken cancellationToken, TimeSpan? limit = null)
    {
        try
        {
            var stream = await ReachProxyAsync(proxy, limit, cancellationToken);
            _contacts.Note(proxy, isLetIn: false);

            return stream;
        }
        catch (CrawlstoneException exception)
        {
            throw _contacts.Judge(proxy, isLetIn: false, exception);
        }
    }

    /// <summary>
    /// Whether a proxy that carries requests asks for a password, or for another one than its own. When it does not,
    /// that says nothing: it may only be too busy to ask.
    /// </summary>
    public async Task<bool> AsksForPasswordAsync(EgressProxy proxy, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await DialProxyAsync(proxy, cancellationToken);

            return await WithinLimitAsync(
                ct => HttpTunnel.AsksForPasswordAsync(stream, proxy.Credentials, ct), limit: null, cancellationToken);
        }
        catch (Exception exception) when (exception is CrawlstoneException or IOException or TimeoutException)
        {
            return false;
        }
    }

    /// <summary>The failure of a proxy that wants another password than its own, or one it does not have.</summary>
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
