namespace Crawlstone.Engine.Search.Options;

// Not only words for a page: the setting of the order holds the providers under these names
public static class SearchProviderLabels
{
    extension(SearchProviderKind provider)
    {
        public string Label =>
            provider switch
            {
                SearchProviderKind.SearXng => "SearXNG",
                SearchProviderKind.Brave => "Brave",
                SearchProviderKind.Serper => "Serper",
                SearchProviderKind.Litescrape => "Litescrape",
                _ => "Unknown"
            };
    }
}
