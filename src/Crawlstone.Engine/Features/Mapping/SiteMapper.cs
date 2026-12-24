using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Mapping.Discovery;
using Crawlstone.Engine.Features.Mapping.Ranking;
using Crawlstone.Engine.Features.Scraping.Requests;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Mapping;

/// <summary>From an address to the pages of its site, the best ones for a search first, within the timeout.</summary>
internal sealed class SiteMapper(RequestLog log, SiteExplorer explorer, AddressRoom room, NetworkClock clock)
    : ISiteMapper
{
    public Task<MapResult> MapAsync(MapRequest request, Caller caller, CancellationToken cancellationToken)
    {
        var target = request with
        {
            Url = TargetUrl.Complete(request.Url)
        };

        return log.RecordAsync(
            RequestKind.Map, caller, entry => MapAsync(target, caller, entry, cancellationToken));
    }

    private async Task<MapResult> MapAsync(
        MapRequest request, Caller caller, RequestEntry entry, CancellationToken cancellationToken)
    {
        entry.Describe(request.Url, LoggedMap.Of(request));
        MapRequestRules.Check(request);

        var start = clock.Now;
        using var span = MappingTelemetry.Start(request.Url);

        try
        {
            var result = await PerformAsync(request, caller, cancellationToken);
            MappingTelemetry.Succeeded(span, result.Links.Count, clock.Since(start));
            entry.Succeed(result.Warnings);

            return result;
        }
        catch (Exception exception)
        {
            MappingTelemetry.Failed(span, exception, clock.Since(start));
            throw;
        }
    }

    private async Task<MapResult> PerformAsync(
        MapRequest request, Caller caller, CancellationToken cancellationToken)
    {
        using var deadline = new Deadline(TimeSpan.FromMilliseconds(request.TimeoutMs), clock, cancellationToken);
        using var share = new AddressShare(room);
        var findings = await explorer.ExploreAsync(new MapRun(request, caller, deadline, share), cancellationToken);

        // Not the deadline's: what was found in time is still to be put in order
        var ranked = request.Search is { } search
            ? LinkRanking.Rank(findings.Links, search, cancellationToken)
            : findings.Links;

        var warnings = ranked.Count > request.Limit
            ? [.. findings.Warnings, $"The site has more pages than the limit of {request.Limit}."]
            : findings.Warnings;

        return new MapResult([.. ranked.Take(request.Limit)], warnings);
    }
}
