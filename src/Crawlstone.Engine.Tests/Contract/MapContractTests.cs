using Firecrawl.Exceptions;
using Firecrawl.Models;
using Crawlstone.Engine.Tests.Contract.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Contract;

public class MapContractTests(ContractFixture fixture) : ContractTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Site_The_Sdk_Lists_Its_Addresses()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html("<a href='/preise'>Preise</a>"));
        var client = await ClientAsync();
        var options = new MapOptions
        {
            Search = "preise",
            Sitemap = "include",
            IncludeSubdomains = true,
            IgnoreQueryParameters = true,
            Limit = 10,
            Timeout = 20_000,
            Integration = "crawlstone-tests"
        };

        // Act
        var map = await client.MapAsync(site.Url("/").AbsoluteUri, options, Ct);

        // Assert
        map.Links!.Select(link => link.Url).Should().Equal(site.Url("/preise").AbsoluteUri, site.Url("/").AbsoluteUri);
    }

    [Fact]
    public async Task Given_A_Private_Address_The_Sdk_Throws_Once()
    {
        // Arrange
        var client = await ClientAsync();

        // Act
        var failure = await Record.ExceptionAsync(() => client.MapAsync("http://169.254.169.254/", null, Ct));

        // Assert
        failure.Assert.Failed<FirecrawlException>(400, "BLOCKED_ADDRESS");
        Calls.Attempts.Should().Be(1);
    }
}
