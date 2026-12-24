using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.Compat.Requests;
using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Features.Mapping;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>Translates both ways; the map itself is the same one the native API runs.</summary>
internal sealed class CompatSiteMapper(ISiteMapper mapper, RequestLog log) : ICompatSiteMapper
{
    public async Task<CompatMapResponse> MapAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken)
    {
        var sent = await CompatJson.ReadBodyAsync<CompatMapRequest>(request, cancellationToken);

        return await log.RecordAsync(RequestKind.Map, caller, async entry =>
        {
            var map = CompatMapMapper.Of(sent);
            var result = await CompatRefusals.Translated(
                () => mapper.MapAsync(map.Request, caller, cancellationToken));
            string[] warnings = [.. map.Warnings, .. result.Warnings];
            entry.Succeed(warnings);

            return new CompatMapResponse(
                Links: [.. result.Links.Select(LinkOf)],
                Warning: warnings is [] ? null : string.Join(" ", warnings));
        });
    }

    private static CompatMapLink LinkOf(MapLink link) => new(link.Url.AbsoluteUri, link.Title, link.Description);
}
