using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Politeness;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Fetch.Robots;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Fetch.Visits;

// Fetches a page in Chrome: its scripts run, and a caller can wait for them or see a picture
internal sealed class BrowserRung(
    BrowserPool pool, ContextProfile profile, EgressNetwork network, HostGate gate, RobotsPolicy robots,
    RetryAfter retryAfter, NetworkClock clock, IOptionsMonitor<FetchingOptions> options,
    IOptionsMonitor<BrowserSettings> settings)
    : IFetchRung
{
    private const long Megabyte = 1024 * 1024;

    public async Task<FetchedPage> FetchAsync(
        FetchRequest request, Egress egress, CancellationToken cancellationToken)
    {
        // Waiting for the host and for a place takes of the same time
        var patience = new PagePatience(request.Timeout, clock);

        // For all hops: one that waited for a place while it holds a page could wait for itself
        using var slot = await EnterHostAsync(request, egress, cancellationToken);
        var page = await LoadAsync(request, egress, patience, cancellationToken);
        if (retryAfter.Read(page.Headers) is { } wait && page.StatusCode is 429 or 503)
            gate.Close(page.FinalUrl.IdnHost, wait);

        return page;
    }

    private async Task<HostSlot> EnterHostAsync(
        FetchRequest request, Egress egress, CancellationToken cancellationToken)
    {
        var access = RobotsAccess.For(request, egress);
        var verdict = await robots.CheckAsync(request.Url, access, cancellationToken);
        var chosen = request.Needs.HostDelay ?? TimeSpan.Zero;
        var delay = verdict.CrawlDelay > chosen ? verdict.CrawlDelay : chosen;

        return await gate.EnterAsync(request.Url.IdnHost, delay, cancellationToken);
    }

    // Most pages a crash takes along are not the one that caused it
    private async Task<FetchedPage> LoadAsync(
        FetchRequest request, Egress egress, PagePatience patience, CancellationToken cancellationToken)
    {
        try
        {
            return await LoadOnceAsync(request, egress, patience, cancellationToken);
        }
        catch (BrowserLostException exception) when (request.Progress.HasBegun)
        {
            throw Lost("Chrome ended while it had the page", exception);
        }
        catch (BrowserLostException)
        {
            return await LoadAgainAsync(request, egress, patience, cancellationToken);
        }
    }

    private async Task<FetchedPage> LoadAgainAsync(
        FetchRequest request, Egress egress, PagePatience patience, CancellationToken cancellationToken)
    {
        try
        {
            return await LoadOnceAsync(request, egress, patience, cancellationToken);
        }
        catch (BrowserLostException exception)
        {
            throw Lost("Chrome ended twice while it loaded the page", exception);
        }
    }

    private static CrawlstoneException Lost(string message, BrowserLostException exception) =>
        new(new CrawlstoneError(ErrorCode.Internal, message), exception);

    private async Task<FetchedPage> LoadOnceAsync(
        FetchRequest request, Egress egress, PagePatience patience, CancellationToken cancellationToken)
    {
        using var lease = await pool.LeaseAsync(
            egress, profile.Create(request), cancellationToken, request.Traffic, request.Owner);
        var loading = VisitAsync(lease, request, egress, patience, cancellationToken);

        try
        {
            // Leaving disposes the lease, whose end stops what still runs
            return await loading.WaitAsync(cancellationToken);
        }
        catch (PlaywrightException exception)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw await ExplainAsync(lease, exception);
        }
        finally
        {
            _ = loading.ContinueWith(done => done.Exception, TaskScheduler.Default);
        }
    }

    private async Task<FetchedPage> VisitAsync(
        BrowserLease lease, FetchRequest request, Egress egress, PagePatience patience,
        CancellationToken cancellationToken)
    {
        var current = settings.CurrentValue;
        await CallerCookies.AddAsync(lease.Context, request);
        await new ResourceFilter(request.Needs, current).AttachAsync(lease.Context);

        var limits = new PageLimits(
            Bytes: options.CurrentValue.MaxBodyMegabytes * Megabyte,
            Quiet: TimeSpan.FromMilliseconds(current.SettleMs),
            LongestSettle: TimeSpan.FromMilliseconds(current.MaxSettleMs),
            LongestAction: TimeSpan.FromSeconds(current.ActionTimeoutSeconds));

        var plan = new VisitPlan(request, profile.LanguagesOf(request), CreateAdmission(), limits, patience);
        var flood = PageFlood.Watch(lease.Context);
        var visit = await PageVisit.CreateAsync(lease, plan, clock);
        var loading = visit.LoadAsync(cancellationToken);
        await Task.WhenAny(loading, visit.Crash, visit.BreakOff, flood.Passed);
        if (loading.IsCompleted) return await loading;
        if (visit.BreakOff.IsCompleted) throw visit.BrokenOff();
        throw visit.Crash.IsCompleted ? Crashed(request.Url) : Flooded(request.Url);

        // As the HTTP rung does; the gateway checks the address again when it dials
        Func<Uri, Task> CreateAdmission()
        {
            var origin = Origins.Of(request.Url);

            return async url =>
            {
                if (Origins.Of(url) == origin) return;

                await network.EnsureAllowedAsync(url, egress, cancellationToken);
                var access = RobotsAccess.For(request, egress);
                var verdict = await robots.CheckAsync(url, access, cancellationToken);
                verdict.ThrowIfDenied();
                origin = Origins.Of(url);
            };
        }
    }

    private static async Task<Exception> ExplainAsync(BrowserLease lease, PlaywrightException exception) =>
        await lease.Chrome.HasEndedAsync()
            ? new BrowserLostException(exception)
            : new CrawlstoneException(
                new CrawlstoneError(ErrorCode.Unprocessable, "The page could not be read in the browser"), exception);

    private static CrawlstoneException Crashed(Uri url) =>
        new(new CrawlstoneError(ErrorCode.Unprocessable, $"The page of {url.IdnHost} crashed the browser's tab"));

    private static CrawlstoneException Flooded(Uri url) =>
        new(new CrawlstoneError(
            ErrorCode.Unprocessable,
            $"The page of {url.IdnHost} was ended: it writes or requests far more than a page needs"));
}
