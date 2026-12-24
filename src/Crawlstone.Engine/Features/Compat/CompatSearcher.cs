using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.Compat.Requests;
using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Persistence;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>Translates both ways; the search itself is the same one the native API runs.</summary>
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
