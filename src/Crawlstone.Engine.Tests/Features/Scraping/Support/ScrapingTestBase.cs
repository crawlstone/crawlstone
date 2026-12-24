using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Features.Scraping.Support;

[Collection(nameof(ScrapingTestCollection))]
public abstract class ScrapingTestBase(ScrapingFixture fixture) : TestBase(fixture)
{
    protected static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    protected static Caller Job => new(CallerKind.Job, null, "Crawl");

    protected ScrapingTestData Scraping => Data.Of<ScrapingTestData>();

    protected IScraper Scraper => Host.Services.GetRequiredService<IScraper>();

    // A site of the test's own, with one page
    protected SiteHost Site() => Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(Scraping.Page));

    protected static ScrapeRequest PageOf(SiteHost site) =>
        new()
        {
            Url = site.Url("/")
        };

    protected Task<ScrapeResult> ScrapeAsync(ScrapeRequest request) => Scraper.ScrapeAsync(request, Member, Ct);

    protected Task<IssuedApiKey> IssueKeyAsync() =>
        Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Scraping.Text), Member, Ct);
}
