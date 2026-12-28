using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Firecrawl;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Contract.Support;

[Collection(nameof(ContractTestCollection))]
public abstract class ContractTestBase(ContractFixture fixture) : TestBase(fixture)
{
    private const string ApiUrl = "http://localhost";

    protected new ContractFixture Fixture { get; } = fixture;

    protected ScrapingTestData Scraping => Data.Of<ScrapingTestData>();

    protected CountingHandler Calls { get; } = new(fixture.Host.GetTestServer().CreateHandler());

    protected SiteHost Site() => Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(Scraping.Page));

    protected async Task<FirecrawlClient> ClientAsync(int? requestsPerMinute = null, string? keyName = null)
    {
        var member = new Caller(CallerKind.User, null, "Anna Gruber");
        var issued = await Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(keyName ?? Scraping.Text, requestsPerMinute), member, Ct);

        return ClientWith(issued.Secret.Reveal());
    }

    // As an app makes one, but it tries again once and at once
    protected FirecrawlClient ClientWith(string key) =>
        new(
            apiKey: key,
            apiUrl: ApiUrl,
            maxRetries: 1,
            backoffFactor: 0,
            httpClient: new HttpClient(Calls)
        );
}
