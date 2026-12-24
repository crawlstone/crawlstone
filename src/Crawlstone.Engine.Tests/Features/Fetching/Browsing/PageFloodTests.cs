using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

// What a page can pile up in the process all pages share
public class PageFloodTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    private const string Writing =
        "const text = 'x'.repeat(5e6); setInterval(() => { for (let i = 0; i < 20; i++) console.log(text + i); }, 1);";

    [Theory]
    [InlineData(Writing)]
    [InlineData("setInterval(() => { for (let i = 0; i < 9000; i++) console.log(i); }, 1);")]
    [InlineData("setInterval(() => { throw 'x'.repeat(5e6); }, 1);")]
    [InlineData("const body = 'x'.repeat(4e6); setInterval(() => fetch('/', { method: 'POST', body }).catch(() => {}), 10);")]
    [InlineData("const url = '/?' + 'x'.repeat(1e6); setInterval(() => fetch(url).catch(() => {}), 10);")]
    [InlineData("let i = 0; setInterval(() => { for (let k = 0; k < 200; k++) fetch('/' + i++).catch(() => {}); }, 1);")]
    public async Task Given_A_Flood_The_Page_Is_Ended_And_The_Next_One_Loads(string script)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Scripted(script)));
        var calm = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));

        // Act
        var error = await Loading(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.Unprocessable);
        var page = await LoadAsync(PageAt(calm.Url("/")));

        // Assert
        error.Message.Should().Contain("far more than a page needs");
        TextOf(page).Should().Contain(Pages.Title);
    }

    [Fact]
    public async Task Given_A_Flood_From_A_Worker_The_Page_Is_Ended()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(Scripted("new Worker('/worker.js');")))
            .Answer("/worker.js", SiteAnswers.Text(Writing, "text/javascript"));

        // Act & Assert
        await Loading(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.Unprocessable);
    }

    [Fact]
    public async Task Given_A_Page_That_Says_And_Loads_A_Lot_It_Is_Read()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $$"""
            <title>{{Pages.Title}}</title>{{Pages.Article}}<script>
              for (let i = 0; i < 5000; i++) console.log('row ' + i, { i });
              for (let i = 0; i < 500; i++) fetch('/' + i);
            </script>
            """));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Contain(Pages.Title);
    }
}
