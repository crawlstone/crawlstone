using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Tests.Fetch.Support;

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
