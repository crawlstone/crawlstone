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

    /// <summary>For a connection that never came about, whatever the socket threw.</summary>
    public static FlintException TranslateDial(Exception exception, Uri url) =>
        Translate(new HttpRequestException(HttpRequestError.ConnectionError, exception.Message, exception), url);

    public static FailureStage StageOf(FlintException failure) =>
        failure.Error.Code switch
        {
            ErrorCode.Timeout => FailureStage.Broken,
            ErrorCode.TlsFailed => IsUntrusted(failure) ? FailureStage.Final : FailureStage.Broken,
            ErrorCode.ConnectionFailed => HasConnected(failure) ? FailureStage.Broken : FailureStage.Unreachable,
            _ => FailureStage.Final
        };

    /// <summary>What the proxy did wrong, or null when it is not to blame.</summary>
    public static ProxyFault? FaultOf(FlintException failure) =>
        Chain(failure).OfType<ProxyFaultException>().FirstOrDefault()?.Fault;

    /// <summary>What the proxy itself said, also where that only made it suspect.</summary>
    public static ProxyFault? FaultBehind(FlintException failure) =>
        Chain(failure).OfType<ProxyFaultException>().LastOrDefault()?.Fault;

    /// <summary>Whether another proxy would have reached the site for all we know.</summary>
    public static bool IsOfProxy(FlintException failure) =>
        FaultOf(failure) is ProxyFault.Unreachable or ProxyFault.WrongPassword;

    /// <summary>Whether the proxy failed and most likely not over the site, so that another one may bring it.</summary>
    public static bool IsLikelyOfProxy(FlintException failure) =>
        IsOfProxy(failure) || FaultOf(failure) is ProxyFault.Suspect;

    /// <summary>Whether a connection that had come about ended before an answer.</summary>
    public static bool IsBrokenOff(Exception exception) =>
        exception is HttpRequestException && !Chain(exception).OfType<FlintException>().Any();

    /// <summary>Whether the proxy has a rule against the connection, which says nothing about the site.</summary>
    public static bool IsForbidden(FlintException failure) =>
        Chain(failure).OfType<ProxyFaultException>().Any(exception => exception.IsForbidden);

    /// <summary>Whether the proxy says itself that it has too many requests.</summary>
    public static bool IsBusy(FlintException failure) =>
        Chain(failure).OfType<ProxyFaultException>().Any(exception => exception.IsBusy);

    // The check of a certificate throws by itself, an alert of the other side arrives as the cause
    private static bool IsUntrusted(FlintException failure) =>
        Chain(failure).OfType<AuthenticationException>().Any(exception => exception.InnerException is null);

    private static bool HasConnected(FlintException failure)
    {
        var chain = Chain(failure).ToList();

        return !HasError(chain, HttpRequestError.ConnectionError)
            && !chain.OfType<ProxyFaultException>().Any()
            && !chain.OfType<TimeoutException>().Any();
    }

    private static (ErrorCode Code, string Message) Describe(IReadOnlyList<Exception> chain, string host)
    {
        if (chain.Any(IsTlsFailure))
            return (ErrorCode.TlsFailed, $"No secure connection to {host}: its certificate or TLS setup was refused");

        if (chain.OfType<TimeoutException>().Any())
            return (ErrorCode.ConnectionFailed, $"The host {host} did not accept a connection in time");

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
