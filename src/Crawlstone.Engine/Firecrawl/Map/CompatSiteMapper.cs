using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Map;
using Crawlstone.Engine.Map.Results;

namespace Crawlstone.Engine.Firecrawl.Map;

// Translates both ways; the map itself is the same one the native API runs
internal sealed class CompatSiteMapper(ISiteMapper mapper, RequestLog log) : ICompatSiteMapper
{
    private const string NoOptions = "{}";

    public async Task<CompatMapResponse> MapAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken)
    {
        var sent = await CompatJson.ReadBodyAsync<CompatMapRequest>(request, cancellationToken);

        return await log.RecordAsync(RequestKind.Map, caller, async entry =>
        {
            var map = CompatMapMapper.Of(sent);

            // The mapper describes it whole, but never sees one that is refused before
            entry.Describe(map.Request.Url, NoOptions);
            var result = await CompatRefusals.Translated(
                () => mapper.MapAsync(map.Request, caller, cancellationToken));
            string[] warnings = [.. map.Warnings, .. result.Warnings];
            entry.Succeed(warnings);

            return new CompatMapResponse(
                Links: [.. result.Links.Select(LinkOf)],
                Warning: warnings is [] ? null : string.Join(" ", warnings),
                Id: request.HttpContext.RequestId,
                SitemapFound: result.SitemapFound);
        });
    }

    private static CompatMapLink LinkOf(MapLink link) => new(link.Url.AbsoluteUri, link.Title, link.Description);
}
