using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>Talks to an HTTP proxy itself, above all to open a tunnel; then the stream is the target's.</summary>
internal static class HttpTunnel
{
    private const int LongestAnswer = 16 * 1024;

    // No such name ever exists (RFC 6761)
    private const string RequestForNobody =
        "GET http://nobody.invalid/ HTTP/1.1\r\nHost: nobody.invalid\r\nConnection: close\r\n";

    public static async Task OpenAsync(
        Stream proxy, DnsEndPoint target, NetworkCredential? credentials, CancellationToken cancellationToken)
    {
        var authority = $"{target.Host}:{target.Port.ToString(CultureInfo.InvariantCulture)}";
        var request = $"CONNECT {authority} HTTP/1.1\r\nHost: {authority}\r\n";

        var status = await AskAsync(proxy, request, credentials, cancellationToken);
        if (status is >= 200 and < 300) return;

        throw status switch
        {
            0 => BrokenOff(null),
            (int)HttpStatusCode.ProxyAuthenticationRequired => WrongPassword(),
            _ => RefusedWith(status, target.Host)
        };
    }

    /// <summary>Whether the proxy wants a password, or another one, for a page that no site can answer for.</summary>
    public static async Task<bool> AsksForPasswordAsync(
        Stream proxy, NetworkCredential? credentials, CancellationToken cancellationToken)
    {
        var status = await AskAsync(proxy, RequestForNobody, credentials, cancellationToken);

        return status is (int)HttpStatusCode.ProxyAuthenticationRequired;
    }

    /// <summary>What proves to a proxy whose request it is.</summary>
    public static AuthenticationHeaderValue LoginOf(NetworkCredential credentials)
    {
        var pair = Encoding.UTF8.GetBytes($"{credentials.UserName}:{credentials.Password}");

        return new AuthenticationHeaderValue("Basic", Convert.ToBase64String(pair));
    }

    public static CrawlstoneException Refused(string message, Exception? cause = null) =>
        Failure(new ProxyFaultException(ProxyFault.RefusedSite, message, cause));

    public static CrawlstoneException Suspect(string message, Exception? cause) =>
        Failure(new ProxyFaultException(ProxyFault.Suspect, message, cause));

    public static CrawlstoneException BrokenOff(Exception? cause) =>
        Suspect("The proxy took the connection and broke it off", cause);

    /// <summary>For a proxy that broke off, let nothing through for a while and can't be tested.</summary>
    public static CrawlstoneException Broken(CrawlstoneException suspicion) =>
        Failure(new ProxyFaultException(ProxyFault.Unreachable, suspicion.Error.Message, suspicion));

    public static CrawlstoneException WrongPassword() =>
        Failure(new ProxyFaultException(ProxyFault.WrongPassword, "The proxy rejected the credentials"));

    private static CrawlstoneException RefusedWith(int status, string host)
    {
        var message = $"The proxy opened no connection to {host} (status {status})";
        var fault = new ProxyFaultException(ProxyFault.RefusedSite, message)
        {
            IsForbidden = status is >= 400 and < 500 and not (int)HttpStatusCode.TooManyRequests,
            IsBusy = status is (int)HttpStatusCode.TooManyRequests
        };

        return Failure(fault);
    }

    // The cause marks it as a site that was never reached
    private static CrawlstoneException Failure(ProxyFaultException fault) =>
        new(new CrawlstoneError(ErrorCode.ConnectionFailed, fault.Message), fault);

    // The status of the answer, 0 when the proxy broke off
    private static async Task<int> AskAsync(
        Stream proxy, string request, NetworkCredential? credentials, CancellationToken cancellationToken)
    {
        if (credentials is not null) request += $"Proxy-Authorization: {LoginOf(credentials)}\r\n";
        await proxy.WriteAsync(Encoding.ASCII.GetBytes(request + "\r\n"), cancellationToken);

        return await ReadStatusAsync(proxy, cancellationToken);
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
