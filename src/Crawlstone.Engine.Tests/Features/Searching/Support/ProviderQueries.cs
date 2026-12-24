using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Features.Searching.Providers;

namespace Crawlstone.Engine.Tests.Features.Searching.Support;

internal static class ProviderQueries
{
    public static ProviderQuery Of(string text, SearchSource source = SearchSource.Web) =>
        new(
            Text: text,
            Source: source,
            Count: 10,
            Page: 1,
            TimeRange: null,
            Country: null,
            Language: null,
            Location: null,
            SafeSearch: false);
}
