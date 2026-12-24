using System.Security.Authentication;
using System.Text.RegularExpressions;
using Crawlstone.Engine.Features.Fetching.Http;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>Turns Chrome's `net::ERR_...` into the codes both APIs know.</summary>
internal static partial class NavigationFailures
{
    private const string OtherError = "ERR_FAILED";

    public static bool IsAborted(string message) => ErrorIn(message) is "ERR_ABORTED";

    /// <summary>
    /// Whether an answer that had begun ended too soon. With the others Chrome stays where it was, shows a page of its
    /// own, or never got through to the site.
    /// </summary>
    public static bool IsBrokenOff(string message)
    {
        var error = ErrorIn(message);

        return error is not ("ERR_ABORTED" or "ERR_HTTP_RESPONSE_CODE_FAILURE" or "ERR_TUNNEL_CONNECTION_FAILED")
            && !error.StartsWith("ERR_PROXY_", StringComparison.Ordinal)
            && !error.StartsWith("ERR_BLOCKED_BY_", StringComparison.Ordinal);
    }

    /// <summary>As the HTTP rung says it.</summary>
    public static CrawlstoneException BrokenOff(string error, Uri url) =>
        Failure(
            ErrorCode.ConnectionFailed, $"The connection to {url.IdnHost} ended before the page was complete",
            new PlaywrightException(error));

    /// <summary>Whether the gateway may have made no connection, which then knows better than Chrome why.</summary>
    public static bool IsOfGateway(string message, Uri url) =>
        ErrorIn(message) switch
        {
            "ERR_TUNNEL_CONNECTION_FAILED" or "ERR_PROXY_CONNECTION_FAILED" => true,

            // Its empty refusal over http looks like one of the site; inside a tunnel only the site answers
            "ERR_HTTP_RESPONSE_CODE_FAILURE" => url.Scheme == Uri.UriSchemeHttp,
            _ => false
        };

    public static CrawlstoneException Translate(string message, Uri url, Exception? cause)
    {
        var error = ErrorIn(message);
        var host = url.IdnHost;

        return error switch
        {
            "ERR_NAME_NOT_RESOLVED" =>
                Failure(ErrorCode.DnsFailed, $"The host {host} has no address", cause),

            "ERR_TOO_MANY_REDIRECTS" =>
                Failure(ErrorCode.ConnectionFailed, $"The host {host} redirects in a circle", cause),

            _ when error.StartsWith("ERR_CERT_", StringComparison.Ordinal) =>
                Untrusted(host),

            _ when error.StartsWith("ERR_SSL_", StringComparison.Ordinal) =>
                Failure(ErrorCode.TlsFailed, $"No secure connection to {host} came about", cause),

            "ERR_EMPTY_RESPONSE" or "ERR_CONNECTION_CLOSED" or "ERR_CONNECTION_RESET" =>
                Failure(ErrorCode.ConnectionFailed, $"The host {host} closed the connection without a page", cause),

            // People read the message, and the log has the cause
            _ => Failure(
                ErrorCode.ConnectionFailed, $"The page of {host} did not load", cause ?? new PlaywrightException(error))
        };
    }

    private static string ErrorIn(string message)
    {
        var match = NetError().Match(message);

        return match.Success
            ? match.Value
            : OtherError;
    }

    // As the HTTP rung's own check throws, which marks the failure as final
    private static CrawlstoneException Untrusted(string host) =>
        Failure(ErrorCode.TlsFailed, $"The certificate of {host} is not trusted", new AuthenticationException());

    private static CrawlstoneException Failure(ErrorCode code, string message, Exception? cause) =>
        cause is null
            ? new CrawlstoneException(new CrawlstoneError(code, message))
            : new CrawlstoneException(new CrawlstoneError(code, message), cause);

    [GeneratedRegex("ERR_[A-Z0-9_]+")]
    private static partial Regex NetError();
}
