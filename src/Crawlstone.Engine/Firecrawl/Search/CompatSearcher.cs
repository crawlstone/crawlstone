using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Search;

namespace Crawlstone.Engine.Firecrawl.Search;

// Translates both ways; the search itself is the same one the native API runs
internal sealed class CompatSearcher(ISearcher searcher, CompatSearchMapper mapper, RequestLog log, Ids ids)
    : ICompatSearcher
{
    private const string NoOptions = "{}";

    public async Task<CompatSearchResponse> SearchAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken)
    {
        var sent = await CompatJson.ReadBodyAsync<CompatSearchRequest>(request, cancellationToken);

        return await log.RecordAsync(RequestKind.Search, caller, async entry =>
        {
            // The searcher describes it whole, but never sees one that is refused before
            entry.DescribeSearch(sent.Query ?? "", NoOptions);
            var search = await mapper.MapAsync(sent, cancellationToken);
            var result = await CompatRefusals.Translated(
                () => searcher.SearchAsync(search.Request, caller, cancellationToken));
            var answer = new CompatSearchResults(new CompatDocuments(request.Origin)).Of(ids.New(), result, search);
            entry.Succeed([.. search.Warnings, .. result.Warnings]);

            return answer;
        });
    }
}
