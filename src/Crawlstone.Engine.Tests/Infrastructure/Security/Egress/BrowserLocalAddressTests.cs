using System.Text.Json;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Infrastructure.Security.Egress.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Egress;

// Files of the machine and pages of Chrome itself, which a page or its caller could lead the browser to
public class BrowserLocalAddressTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    public static TheoryData<string, string> Ways { get; } = new MatrixTheoryData<string, string>(
        ["frame", "location", "header", "link", "action"],
        ["file://", "view-source:file://", "chrome://version"]);

    [Theory]
    [MemberData(nameof(Ways))]
    public async Task Given_A_Way_To_An_Address_Of_The_Machine_Nothing_Of_It_Is_In_The_Result(
        string way, string address)
    {
        // Arrange
        using var target = LocalTarget.Of(address);
        var site = Site.NewHost().Answer("/", target.LedToBy(way, Pages.Article));
        var request = PageAt(site.Url("/"), needs => needs with { Actions = target.ActionsOf(way) });

        // Act
        var result = await ResultOfAsync(request);

        // Assert
        site.Paths.Should().Contain("/");
        result.Should().NotContain(target.Content);
        result.Should().Contain(way is "header" ? "CrawlstoneException" : Pages.Article);
    }

    // The page, or all that is known of its failure
    private async Task<string> ResultOfAsync(FetchRequest request)
    {
        try
        {
            var page = await LoadAsync(request);
            return $"{page.FinalUrl} {TextOf(page)} {JsonSerializer.Serialize(page.Actions)}";
        }
        catch (CrawlstoneException exception)
        {
            return $"{exception}";
        }
    }
}
