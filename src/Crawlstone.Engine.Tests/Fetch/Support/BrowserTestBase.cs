using System.Text;
using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Fetch.Visits;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Support;

[Collection(nameof(BrowserTestCollection))]
public abstract class BrowserTestBase(BrowserFixture fixture) : TestBase(fixture)
{
    protected FetchingTestData Pages => Data.Of<FetchingTestData>();

    internal TestProxies Proxies => ((BrowserFixture)Fixture).Proxies;

    protected TestSite Site => Fixture.Site;

    internal BrowserRung Rung => Host.Services.GetRequiredService<BrowserRung>();

    internal BrowserPool Pool => Host.Services.GetRequiredService<BrowserPool>();

    protected static FetchRequest PageAt(Uri url) => FetchRequests.Page(url);

    protected static FetchRequest PageAt(Uri url, Func<FetchNeeds, FetchNeeds> change) =>
        FetchRequests.Page(url) with
        {
            Needs = change(FetchNeeds.Plain)
        };

    protected Task<FetchedPage> LoadAsync(FetchRequest request) => Rung.FetchAsync(request, Egress.Direct, Ct);

    protected Func<Task> Loading(FetchRequest request) => () => LoadAsync(request);

    protected static string TextOf(FetchedPage page) => Encoding.UTF8.GetString(page.Body);

    // A page whose text comes from its script
    protected static string Scripted(string script) =>
        $"<!doctype html><html><head><title>App</title></head><body><main id=\"app\"></main><script>{script}</script></body></html>";
}
