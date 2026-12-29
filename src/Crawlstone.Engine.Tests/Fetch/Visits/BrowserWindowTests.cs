using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Fetch.Visits;

public class BrowserWindowTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    private const string Told =
        """
        <body><script>
          document.body.append(`${innerWidth}x${innerHeight} ${matchMedia('(prefers-color-scheme: dark)').matches}`);
        </script></body>
        """;

    [Fact]
    public async Task Given_A_Viewport_And_Dark_Colors_The_Page_Sees_Them()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Told));
        var needs = FetchNeeds.Plain with
        {
            Viewport = new Viewport(800, 600),
            ColorScheme = PageColors.Dark
        };

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")) with { Needs = needs });

        // Assert
        TextOf(page).Should().Contain("800x600 true");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Frame_Its_Text_Is_In_The_Page_Unless_It_Is_Not_Wanted(bool isWanted)
    {
        // Arrange
        const string html = "<p>Well</p><iframe src=\"/frame\" width=600 height=400></iframe>";
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(html))
            .Answer("/frame", SiteAnswers.Html("<p>Pump of the frame</p>"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")) with
        {
            Needs = FetchNeeds.Plain with
            {
                IncludeFrames = isWanted
            }
        });

        // Assert
        TextOf(page).Contains("Pump of the frame", StringComparison.Ordinal).Should().Be(isWanted);
        TextOf(page).Should().Contain("Well");
    }
}
