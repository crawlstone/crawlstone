using System.Net;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching.Http;

/// <summary>
/// Tells what a site said from what the proxy said that carried the request, since without a tunnel both arrive the
/// same way. Whether a tunnel opens is up to the proxy alone, so a site can't put a fault of its own on it.
/// </summary>
internal sealed class CarriedAnswers(EgressNetwork network)
{
    private const int SecurePort = 443;

    /// <summary>Throws when the answer is the proxy's own; `isLoggedIn` when the proxy got its password.</summary>
    public async Task EnsureOfSiteAsync(
        HttpVisit visit, HttpAnswer answer, bool isLoggedIn, CancellationToken cancellationToken)
    {
        if (visit.Egress.Proxy is not { } proxy || !proxy.Carries(visit.Url)) return;

        // Without the login it did not ask for its password when it was asked itself, so the site did
        if (answer.StatusCode is 407 && proxy.Credentials is not null && !isLoggedIn) return;

        if (answer.StatusCode is 407)
            await EnsurePasswordIsRightAsync(visit, cancellationToken);
        else if (answer.StatusCode is 502 or 503 or 504)
            await EnsureSiteIsReachedAsync(visit, cancellationToken);
        else
            network.NoteCarried(proxy);
    }

    /// <summary>Throws when the proxy rather than the site ended a connection without an answer.</summary>
    public async Task EnsureBrokenBySiteAsync(HttpVisit visit, CancellationToken cancellationToken)
    {
        if (visit.Egress.Proxy?.Carries(visit.Url) is not true) return;

        var failure = await FindFailureAsync(visit, visit.Url.Port, cancellationToken);
        if (failure is null || NetworkFailures.IsForbidden(failure)) return;

        // It took the request before it broke off, so a password refused only now is no proof against it
        throw NetworkFailures.FaultOf(failure) is ProxyFault.WrongPassword
            ? HttpTunnel.BrokenOff(failure)
            : failure;
    }

    private async Task EnsurePasswordIsRightAsync(HttpVisit visit, CancellationToken cancellationToken)
    {
        var failure = await FindFailureAsync(visit, visit.Url.Port, cancellationToken);

        // Many proxies open tunnels to this port alone, and say so before they ask for the password
        if (failure is not null && NetworkFailures.IsForbidden(failure))
            failure = await FindFailureAsync(visit, SecurePort, cancellationToken);

        if (failure is not null && NetworkFailures.FaultBehind(failure) is ProxyFault.WrongPassword) throw failure;
    }

    // A proxy that does not reach the site opens no tunnel to it either
    private async Task EnsureSiteIsReachedAsync(HttpVisit visit, CancellationToken cancellationToken)
    {
        var failure = await FindFailureAsync(visit, visit.Url.Port, cancellationToken);
        if (failure is not null && !HasRuleAgainstTunnels(failure)) throw failure;
    }

    // It took the password with the request, so one it refuses for a tunnel is a rule as well
    private static bool HasRuleAgainstTunnels(FlintException failure) =>
        NetworkFailures.IsForbidden(failure) || NetworkFailures.FaultBehind(failure) is ProxyFault.WrongPassword;

    private async Task<FlintException?> FindFailureAsync(HttpVisit visit, int port, CancellationToken cancellationToken)
    {
        try
        {
            var site = new DnsEndPoint(visit.Url.IdnHost, port);
            await using var tunnel = await network.DialAsync(site, visit.Egress, cancellationToken);

            return null;
        }
        catch (FlintException failure)
        {
            return failure;
        }
    }
}
