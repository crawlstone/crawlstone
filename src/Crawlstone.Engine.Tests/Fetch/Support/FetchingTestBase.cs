using System.Text;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Support;

[Collection(nameof(FetchingTestCollection))]
public abstract class FetchingTestBase(FetchingFixture fixture) : TestBase(fixture)
{
    protected FetchingTestData Pages => Data.Of<FetchingTestData>();

    protected TestSite Site => Fixture.Site;

    protected IPageFetcher Fetcher => Host.Services.GetRequiredService<IPageFetcher>();

    protected static FetchRequest PageAt(Uri url) => FetchRequests.Page(url);

    protected Func<Task> Fetching(FetchRequest request) => () => Fetcher.FetchAsync(request, Ct);

    protected static string TextOf(FetchOutcome outcome) => Encoding.UTF8.GetString(outcome.Page.Body);
}
