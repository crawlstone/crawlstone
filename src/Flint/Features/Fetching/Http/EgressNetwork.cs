using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using Flint.Features.Fetching.Addresses;
using Flint.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Flint.Features.Fetching.Http;

/// <summary>Opens every connection of a fetch, and only to what the guard let through.</summary>
internal sealed class EgressNetwork(AddressGuard guard, IOptions<EgressOptions> options)
{
    private readonly Uri? _systemProxy = options.Value.SystemProxyAddress;

    /// <summary>Refuses a URL before anything is asked of its host.</summary>
    public async Task EnsureAllowedAsync(Uri url, Egress egress, CancellationToken cancellationToken)
    {
        if (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps)
            throw new FlintException(new FlintError(ErrorCode.BlockedAddress, "Only http and https URLs are fetched"));

        if (_systemProxy is null && egress.Proxy is null)
            await guard.ResolveAsync(url.IdnHost, url.Port, cancellationToken);
        else
            await guard.EnsureProxiedAsync(url.IdnHost, url.Port, cancellationToken);
    }

    /// <summary>A connection to a site: to an address just checked, or through the system proxy.</summary>
    public async Task<Stream> DialSiteAsync(DnsEndPoint site, CancellationToken cancellationToken)
    {
        if (_systemProxy is not null)
        {
            await guard.EnsureProxiedAsync(site.Host, site.Port, cancellationToken);
            return await DialThroughAsync(_systemProxy, site, cancellationToken);
        }

        var addresses = await guard.ResolveAsync(site.Host, site.Port, cancellationToken);

        return await ConnectAsync(addresses, site.Port, cancellationToken);
    }

    /// <summary>
    /// A connection to a proxy, which the owner chose and which may be private. One on the internet is reached through
    /// the system proxy as well.
    /// </summary>
    public async Task<Stream> DialProxyAsync(DnsEndPoint proxy, CancellationToken cancellationToken)
    {
        if (_systemProxy is not null && await IsPublicAsync(proxy, cancellationToken))
            return await DialThroughAsync(_systemProxy, proxy, cancellationToken);

        return await ConnectAsync(proxy.Host, proxy.Port, cancellationToken);
    }

    private async Task<bool> IsPublicAsync(DnsEndPoint proxy, CancellationToken cancellationToken)
    {
        try
        {
            await guard.EnsureProxiedAsync(proxy.Host, proxy.Port, cancellationToken);
            return true;
        }
        catch (FlintException)
        {
            return false;
        }
    }

    private static async Task<Stream> DialThroughAsync(
        Uri systemProxy, DnsEndPoint target, CancellationToken cancellationToken)
    {
        var stream = await ConnectAsync(systemProxy.IdnHost, systemProxy.Port, cancellationToken);
        try
        {
            if (systemProxy.Scheme == Uri.UriSchemeHttps)
                stream = await SecureAsync(stream, systemProxy.IdnHost, cancellationToken);

            await HttpTunnel.OpenAsync(stream, target, CredentialsOf(systemProxy), cancellationToken);
            return stream;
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
