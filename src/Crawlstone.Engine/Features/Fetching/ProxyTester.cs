using Crawlstone.Engine.Features.Fetching.Http;
using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Features.Proxies.Checking;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Fetching;

/// <summary>Tests a proxy the way a page uses it, and looks without it whether the test page is there.</summary>
internal sealed class ProxyTester(ProxyConnections connections, RedirectFollower redirects, NetworkClock clock)
    : IProxyTester
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(15);

    // Only the status counts
    private static readonly BodyLimit Body = new(64 * 1024, CutsOff: true);

    public async Task<ProxyTest> TestAsync(ProxyEndpoint proxy, Uri page, CancellationToken cancellationToken)
    {
        var start = clock.Now;
        var egress = Egress.Through(connections.To(proxy));
        var (problem, fault) = await TryAsync(page, egress, cancellationToken);
        var duration = clock.Since(start);
        if (problem is null) return new ProxyTest(ProxyTestOutcome.Passed, "The test page answered", duration);
        if (fault is ProxyFault.WrongPassword) return new ProxyTest(ProxyTestOutcome.WrongPassword, problem, duration);
        if (fault is ProxyFault.Unreachable) return new ProxyTest(ProxyTestOutcome.Failed, problem, duration);

        var (missing, _) = await TryAsync(page, Egress.Direct, cancellationToken);

        return missing is null
            ? new ProxyTest(ProxyTestOutcome.Failed, problem, duration)
            : new ProxyTest(
                ProxyTestOutcome.Unknown, "The test page does not answer without the proxy either", duration);
    }

    private async Task<(string? Problem, ProxyFault? Fault)> TryAsync(
        Uri page, Egress egress, CancellationToken cancellationToken)
    {
        using var limit = new Deadline(Limit, clock, cancellationToken);

        try
        {
            var answer = await redirects.FollowAsync(new HttpVisit(page, egress, Body), EnterFreely, limit.Token);

            // A page that is asked too often is there all the same
            return answer.IsSuccess || answer.StatusCode is 429
                ? (null, null)
                : ($"The test page answered {answer.StatusCode}", null);
        }
        catch (CrawlstoneException exception)
        {
            return (exception.Error.Message, NetworkFailures.FaultBehind(exception));
        }
        catch (OperationCanceledException) when (limit.HasPassed)
        {
            return ($"The test page did not answer within {Limit.TotalSeconds:0} seconds", null);
        }
    }

    private static Task<IDisposable?> EnterFreely(Uri url, bool isNewOrigin, CancellationToken cancellationToken) =>
        Task.FromResult<IDisposable?>(null);
}
