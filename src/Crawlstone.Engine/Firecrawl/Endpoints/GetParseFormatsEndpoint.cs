using Crawlstone.Engine.Firecrawl.Parse;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// The types of files <c>/v2/parse</c> reads.
/// </summary>
public static class GetParseFormatsEndpoint
{
    public const string Route = "/v2/parse/formats";

    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static CompatParseFormats Get(HttpResponse response)
    {
        response.Headers.CacheControl = "private, max-age=3600";

        return new CompatParseFormats(Success: true, new CompatParseFormatsData(CompatFileTypes.All));
    }
}
