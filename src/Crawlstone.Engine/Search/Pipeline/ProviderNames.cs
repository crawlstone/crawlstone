using Crawlstone.Engine.Search.Options;

namespace Crawlstone.Engine.Search.Pipeline;

internal static class ProviderNames
{
    public static string Of(SearchProviderKind provider) =>
        provider switch
        {
            SearchProviderKind.SearXng => "SearXNG",
            _ => provider.ToString()
        };
}
