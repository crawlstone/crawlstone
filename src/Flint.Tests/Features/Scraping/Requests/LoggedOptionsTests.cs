using Flint.Features.Fetching;
using Flint.Features.Scraping.Requests;
using Flint.Tests.Features.Scraping.Support;

namespace Flint.Tests.Features.Scraping.Requests;

public class LoggedOptionsTests : UnitTestBase
{
    private string Secret => Data.Of<ScrapingTestData>().Secret;

    [Fact]
    public void Given_Headers_Typed_Text_Or_A_Script_Their_Content_Is_Left_Out()
    {
        // Arrange
        var headers = new Dictionary<string, string>
        {
            ["Authorization"] = Secret
        };

        var request = ScrapeRequests.Plain with
        {
            Request = new RequestOptions
            {
                Headers = headers
            },
            Browser = new BrowserOptions
            {
                Actions = [new TypeAction { Text = Secret }, new ScriptAction { Source = Secret }]
            }
        };

        // Act
        var options = LoggedOptions.Of(request);

        // Assert
        options.Should().NotContain(Secret);
        options.Should().Contain("Authorization");
        options.Should().Contain("\"script\"");
    }

    [Fact]
    public void Holds_The_Options_Without_The_Url()
    {
        // Act
        var options = LoggedOptions.Of(ScrapeRequests.Plain);

        // Assert
        options.Should().Contain("\"markdown\"");
        options.Should().NotContain("shop.example");
    }
}
