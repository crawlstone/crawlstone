using Crawlstone.Engine.Map;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Bases;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Map;

[Trait("Category", "Live")]
public class LiveMapTests(PostgresServer server) : LiveTestBase(server)
{
    [Fact(Skip = Off, SkipUnless = nameof(IsLive))]
    public async Task Given_A_Public_Site_With_A_Sitemap_Its_Map_Names_The_Pages()
    {
        // Arrange
        await using var fixture = await StartAsync();
        var request = new MapRequest
        {
            Url = new Uri("https://htmx.org/")
        };

        // Act
        var map = await fixture.Host.Services.GetRequiredService<ISiteMapper>().MapAsync(request, Member, Ct);

        // Assert
        map.Warnings.Should().BeEmpty();
        map.Links.Should().HaveCountGreaterThan(150);

        var addresses = map.Links.Select(link => link.Url.AbsoluteUri).ToList();
        addresses.Should().OnlyHaveUniqueItems();
        addresses.Should().Contain("https://htmx.org/docs/");
    }
}
