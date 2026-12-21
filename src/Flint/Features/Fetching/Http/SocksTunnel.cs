using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Flint.Features.Fetching.Http;

/// <summary>Asks a SOCKS5 proxy for a connection (RFC 1928, RFC 1929); afterwards the stream is the target's.</summary>
internal static class SocksTunnel
{
    private const byte Version = 5;

    private const byte PasswordVersion = 1;

    private const byte NoPassword = 0;

    private const byte ByPassword = 2;

    private const byte ConnectCommand = 1;

    private const byte Ipv4 = 1;

    private const byte Name = 3;

    private const byte Ipv6 = 4;

    public static async Task OpenAsync(
        Stream proxy, DnsEndPoint target, NetworkCredential? credentials, CancellationToken cancellationToken)
    {
        await AuthenticateAsync(proxy, credentials, cancellationToken);
        await proxy.WriteAsync(CreateRequest(target), cancellationToken);

        var answer = await ReadAsync(proxy, 4, cancellationToken);
        if (answer[1] != 0) throw HttpTunnel.Refused(
            $"The egress proxy opened no connection to {target.Host} (SOCKS5 answer {answer[1]})");

        await SkipBoundAddressAsync(proxy, answer[3], cancellationToken);
    }

    private static async Task AuthenticateAsync(
        Stream proxy, NetworkCredential? credentials, CancellationToken cancellationToken)
    {
        byte[] offer = credentials is null
            ? [Version, 1, NoPassword]
            : [Version, 2, NoPassword, ByPassword];

        await proxy.WriteAsync(offer, cancellationToken);
        var choice = await ReadAsync(proxy, 2, cancellationToken);
        if (choice[1] == NoPassword) return;
        if (choice[1] != ByPassword || credentials is null)
            throw HttpTunnel.Refused("The egress proxy asks for a password");

        await proxy.WriteAsync(CreateLogin(credentials), cancellationToken);
        var verdict = await ReadAsync(proxy, 2, cancellationToken);
        if (verdict[1] != 0) throw HttpTunnel.Refused("The egress proxy refused its user or password");
    }

    private static byte[] CreateLogin(NetworkCredential credentials) =>
        [PasswordVersion, .. WithLength(credentials.UserName), .. WithLength(credentials.Password)];

    private static byte[] CreateRequest(DnsEndPoint target)
    {
        var port = new byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(port, (ushort)target.Port);

        return [Version, ConnectCommand, 0, .. AddressOf(target.Host), .. port];
    }

    // The proxy looks the name up, as it does for the HTTP rung
    private static byte[] AddressOf(string host)
    {
        if (!IPAddress.TryParse(host, out var literal)) return [Name, .. WithLength(host)];

        var kind = literal.AddressFamily is AddressFamily.InterNetwork
            ? Ipv4
            : Ipv6;

        return [kind, .. literal.GetAddressBytes()];
    }

    private static byte[] WithLength(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);

        return bytes.Length <= byte.MaxValue
            ? [(byte)bytes.Length, .. bytes]
            : throw HttpTunnel.Refused("The egress proxy takes no name and no password over 255 bytes");
    }

    private static async Task SkipBoundAddressAsync(Stream proxy, byte kind, CancellationToken cancellationToken)
    {
        var length = kind switch
        {
            Ipv4 => 4,
            Ipv6 => 16,
            _ => (await ReadAsync(proxy, 1, cancellationToken))[0]
        };

        await ReadAsync(proxy, length + 2, cancellationToken);
    }

    private static async Task<byte[]> ReadAsync(Stream proxy, int length, CancellationToken cancellationToken)
    {
        var bytes = new byte[length];
        await proxy.ReadExactlyAsync(bytes, cancellationToken);

        return bytes;
    }
}
