using System.Security.Authentication;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching.Http;

/// <summary>Turns what the network stack throws into the codes both APIs know, without quoting it.</summary>
internal static class NetworkFailures
{
    public static bool IsHttp2Failure(Exception exception) => Chain(exception).OfType<HttpProtocolException>().Any();

    public static FlintException Translate(Exception exception, Uri url)
    {
        var chain = Chain(exception).ToList();

        // The guard's own refusal, which the handler wraps
        if (chain.OfType<FlintException>().FirstOrDefault() is { } known) return known;

        var (code, message) = Describe(chain, url.IdnHost);

        return new FlintException(new FlintError(code, message), exception);
    }

    private static (ErrorCode Code, string Message) Describe(IReadOnlyList<Exception> chain, string host)
    {
        if (chain.Any(IsTlsFailure))
            return (ErrorCode.TlsFailed, $"No secure connection to {host}: its certificate or TLS setup was refused");

        if (chain.OfType<TimeoutException>().Any())
            return (ErrorCode.ConnectionFailed, $"The host {host} did not accept a connection in time");

        if (HasError(chain, HttpRequestError.ProxyTunnelError))
            return (ErrorCode.ConnectionFailed, $"The proxy opened no connection to {host}");

        return HasError(chain, HttpRequestError.ConnectionError)
            ? (ErrorCode.ConnectionFailed, $"The host {host} refused the connection or can't be reached")
            : (ErrorCode.ConnectionFailed, $"The connection to {host} ended before the page was complete");
    }

    private static bool IsTlsFailure(Exception exception) =>
        exception is AuthenticationException
        or HttpRequestException { HttpRequestError: HttpRequestError.SecureConnectionError };

    private static bool HasError(IReadOnlyList<Exception> chain, HttpRequestError error) =>
        chain.OfType<HttpRequestException>().Any(exception => exception.HttpRequestError == error);

    private static IEnumerable<Exception> Chain(Exception? exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            yield return current;
        }
    }
}
