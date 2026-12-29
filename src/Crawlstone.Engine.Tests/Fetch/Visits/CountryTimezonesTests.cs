using System.Text.Json;
using Crawlstone.Engine.Fetch.Visits;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Fetch.Visits;

public class CountryTimezonesTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    // Chrome opens no page in a timezone it doesn't know
    [Fact]
    public async Task Given_The_Timezone_Of_Any_Country_Chrome_Knows_It()
    {
        // Arrange
        var zones = JsonSerializer.Serialize(CountryTimezones.All);
        var html =
            $$"""
            <body><script>
              const isUnknown = zone => {
                try { new Intl.DateTimeFormat('en', { timeZone: zone }); return false; } catch { return true; }
              };
              document.body.append('unknown: ' + {{zones}}.filter(isUnknown).join() + ';');
            </script></body>
            """;
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(html));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Contain("unknown: ;");
    }

    [Fact]
    public async Task Given_A_Country_The_Page_Has_Its_Time()
    {
        // Arrange
        const string html =
            "<body><script>document.body.append('zone: ' + Intl.DateTimeFormat().resolvedOptions().timeZone)</script>";
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(html));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")) with { Country = "jp" });

        // Assert
        TextOf(page).Should().Contain("zone: Asia/Tokyo");
    }
}
