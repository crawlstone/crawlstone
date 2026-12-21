using System.Globalization;
using System.Net;
using System.Text;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching.Http;

/// <summary>Asks an HTTP proxy for a tunnel by CONNECT; afterwards the stream is the target's.</summary>
internal static class HttpTunnel
{
    private const int LongestAnswer = 16 * 1024;

    public static async Task OpenAsync(
        Stream proxy, DnsEndPoint target, NetworkCredential? credentials, CancellationToken cancellationToken)
    {
        var request = CreateRequest(target, credentials);
        await proxy.WriteAsync(request, cancellationToken);

        var status = await ReadStatusAsync(proxy, cancellationToken);
        if (status is >= 200 and < 300) return;

        throw Refused($"The egress proxy opened no connection to {target.Host} (status {status})");
    }

    // The cause marks it as a site that was never reached
    public static FlintException Refused(string message) =>
        new(
            new FlintError(ErrorCode.ConnectionFailed, message),
            new HttpRequestException(HttpRequestError.ProxyTunnelError, message));

    private static byte[] CreateRequest(DnsEndPoint target, NetworkCredential? credentials)
    {
        var authority = $"{target.Host}:{target.Port.ToString(CultureInfo.InvariantCulture)}";
        var request = $"CONNECT {authority} HTTP/1.1\r\nHost: {authority}\r\n";

        if (credentials is not null)
        {
            var pair = Encoding.UTF8.GetBytes($"{credentials.UserName}:{credentials.Password}");
            request += $"Proxy-Authorization: Basic {Convert.ToBase64String(pair)}\r\n";
        }

        return Encoding.ASCII.GetBytes(request + "\r\n");
    }

    // Byte by byte, since whatever follows the answer already belongs to the target
    private static async Task<int> ReadStatusAsync(Stream proxy, CancellationToken cancellationToken)
    {
        var next = new byte[1];
        var answer = new StringBuilder();

        while (!EndsHeaders(answer))
        {
            var count = await proxy.ReadAsync(next, cancellationToken);
            if (count == 0 || answer.Length >= LongestAnswer) return 0;

            answer.Append((char)next[0]);
        }

        return StatusOf(answer.ToString());
    }

    // The number of `HTTP/1.1 200 Connection established`, 0 when there is none
    private static int StatusOf(string answer)
    {
        var number = answer.Split(' ', 3).ElementAtOrDefault(1);

        return int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var status)
            ? status
            : 0;
    }

    private static bool EndsHeaders(StringBuilder answer) =>
        answer.Length >= 4
        && answer[^1] == '\n'
        && answer[^2] == '\r'
        && answer[^3] == '\n'
        && answer[^4] == '\r';
}
