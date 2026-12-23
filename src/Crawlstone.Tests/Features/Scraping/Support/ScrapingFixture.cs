namespace Crawlstone.Tests.Features.Scraping.Support;

public sealed class ScrapingFixture(PostgresServer server) : FixtureBase(server);
