namespace Crawlstone.Engine.Search.Providers;

// For a provider that refuses a whole query over a place it doesn't know
internal static class PlaceRetry
{
    public static async Task<ProviderResult> AskAsync(
        ProviderQuery query, Func<ProviderQuery, Task<ProviderResult>> ask)
    {
        try
        {
            return await ask(query);
        }
        catch (SearchProviderException failure)
            when (failure.IsRefusedQuery && query is { Location: not null, Page: 1 })
        {
            // Further pages are asked only of a known place
            var withoutLocation = query with
            {
                Location = null
            };

            return await ask(withoutLocation);
        }
    }
}
