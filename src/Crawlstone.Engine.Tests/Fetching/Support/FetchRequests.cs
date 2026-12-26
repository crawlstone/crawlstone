using Crawlstone.Engine.Fetching;

namespace Crawlstone.Engine.Tests.Fetching.Support;

public static class FetchRequests
{
    public static FetchRequest Page(Uri url) =>
        new(
            Url: url,
            Needs: FetchNeeds.Plain,
            Headers: new Dictionary<string, string>(),
            SkipTls: false,
            Proxy: ProxyUse.Auto,
            Country: null,
            Languages: [],
            Timeout: Timeouts.Fetch,
            Purpose: FetchPurpose.Page
        );
}
