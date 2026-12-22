using System.Globalization;
using System.Net;
using System.Text;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching.Http;

/// <summary>Talks to an HTTP proxy itself: it opens a tunnel by CONNECT, after which the stream is the target's.</summary>
internal static class HttpTunnel
{
    private const int LongestAnswer = 16 * 1024;

    // No such name ever exists (RFC 6761)
    private static readonly byte[] RequestForNobody =
        "GET http://nobody.invalid/ HTTP/1.1\r\nHost: nobody.invalid\r\nConnection: close\r\n\r\n"u8.ToArray();

    public static async Task OpenAsync(
        Stream proxy, DnsEndPoint target, NetworkCredential? credentials, CancellationToken cancellationToken)
    {
        var request = CreateRequest(target, credentials);
        await proxy.WriteAsync(request, cancellationToken);

        var status = await ReadStatusAsync(proxy, cancellationToken);
        if (status is >= 200 and < 300) return;

        throw status switch
        {
            0 => BrokenOff(null),
            (int)HttpStatusCode.ProxyAuthenticationRequired => WrongPassword(),
            _ => RefusedWith(status, target.Host)
        };
    }

    /// <summary>Whether the proxy wants a password, asked for a page that no site can answer for.</summary>
    public static async Task<bool> AsksForPasswordAsync(Stream proxy, CancellationToken cancellationToken)
    {
        await proxy.WriteAsync(RequestForNobody, cancellationToken);

        return await ReadStatusAsync(proxy, cancellationToken) is (int)HttpStatusCode.ProxyAuthenticationRequired;
    }

    public static FlintException Refused(string message, Exception? cause = null) =>
        Failure(new ProxyFaultException(ProxyFault.RefusedSite, message, cause));

    public static FlintException Suspect(string message, Exception? cause) =>
        Failure(new ProxyFaultException(ProxyFault.Suspect, message, cause));

    public static FlintException BrokenOff(Exception? cause) =>
        Suspect("The proxy took the connection and broke it off", cause);

    /// <summary>For a proxy that broke off and let nothing through for a while, whatever the site.</summary>
    public static FlintException Broken(FlintException suspicion) =>
        Failure(new ProxyFaultException(ProxyFault.Unreachable, suspicion.Error.Message, suspicion));

    public static FlintException WrongPassword() =>
        Failure(new ProxyFaultException(ProxyFault.WrongPassword, "The proxy rejected the credentials"));

    private static FlintException RefusedWith(int status, string host)
    {
        var message = $"The proxy opened no connection to {host} (status {status})";
        var fault = new ProxyFaultException(ProxyFault.RefusedSite, message)
        {
            IsForbidden = status is >= 400 and < 500
        };

        return Failure(fault);
    }

    // The cause marks it as a site that was never reached
    private static FlintException Failure(ProxyFaultException fault) =>
        new(new FlintError(ErrorCode.ConnectionFailed, fault.Message), fault);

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
