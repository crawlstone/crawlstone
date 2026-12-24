using System.Net;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>
/// Tells what a site said from what the proxy said that carried the request, since without a tunnel both arrive the
/// same way. Whether a tunnel opens is up to the proxy alone, so a site can't put a fault of its own on it.
/// </summary>
internal sealed class CarriedAnswers(EgressNetwork network)
{
    /// <summary>Throws when the answer is the proxy's own, except for a 407, which `ProxyLogins` settles.</summary>
    public async Task EnsureOfSiteAsync(HttpVisit visit, HttpAnswer answer, CancellationToken cancellationToken)
    {
        if (visit.Carrier is not { } proxy) return;

        if (answer.StatusCode is 429 or 502 or 503 or 504)
            await EnsureSiteIsReachedAsync(visit, answer.StatusCode, cancellationToken);
        else
            network.NoteCarried(proxy);
    }

    /// <summary>Throws when the proxy rather than the site ended a connection without an answer.</summary>
    public async Task EnsureBrokenBySiteAsync(HttpVisit visit, CancellationToken cancellationToken)
    {
        if (visit.Carrier is null) return;

        var failure = await FindFailureAsync(visit, cancellationToken);
        if (failure is null || NetworkFailures.IsForbidden(failure)) return;

        // It took the request before it broke off, so a password refused only now is no proof against it
        throw NetworkFailures.FaultOf(failure) is ProxyFault.WrongPassword
            ? HttpTunnel.BrokenOff(failure)
            : failure;
    }

    // A proxy that does not reach the site, or has too many requests, opens no tunnel to it either
    private async Task EnsureSiteIsReachedAsync(HttpVisit visit, int status, CancellationToken cancellationToken)
    {
        var failure = await FindFailureAsync(visit, cancellationToken);
        if (failure is null) return;
        if (!HasRuleAgainstTunnels(failure)) throw failure;
        if (status is 429) await EnsureProxyIsNotBusyAsync(visit, cancellationToken);
    }

    // The rule hides that it has too many requests; anything but a clear word leaves the answer with the site
    private async Task EnsureProxyIsNotBusyAsync(HttpVisit visit, CancellationToken cancellationToken)
    {
        var failure = await network.FindSecureFailureAsync(
            visit.Url.IdnHost, visit.Egress, ProxyLogins.QuestionLimit, cancellationToken);

        if (failure is not null && NetworkFailures.IsBusy(failure)) throw failure;
    }

    // It took the password with the request, so one it refuses for a tunnel is a rule as well
    private static bool HasRuleAgainstTunnels(CrawlstoneException failure) =>
        NetworkFailures.IsForbidden(failure) || NetworkFailures.FaultBehind(failure) is ProxyFault.WrongPassword;

    private Task<CrawlstoneException?> FindFailureAsync(HttpVisit visit, CancellationToken cancellationToken) =>
        network.FindFailureAsync(
            new DnsEndPoint(visit.Url.IdnHost, visit.Url.Port), visit.Egress, cancellationToken);
}
