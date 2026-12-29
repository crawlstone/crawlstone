using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Fetch.Actions;

public class PageInputTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    // Tells each time it is sent
    private const string Form =
        """
        <form onsubmit="event.preventDefault(); document.querySelector('#log').append('sent;')">
          <input id="name">
        </form>
        <p id="log"></p>
        """;

    [Theory]
    [InlineData("anna\n", 1)]
    [InlineData("anna\r", 1)]
    [InlineData("anna\r\n", 1)]
    [InlineData("anna\r\n\r\n", 2)]
    [InlineData("anna\n\r", 2)]
    public async Task Given_A_Text_With_Line_Breaks_Each_Presses_Enter_Once(string text, int times)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Article + Form));
        PageAction[] actions = [new TypeAction { Selector = "#name", Text = text }];

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Actions = actions }));

        // Assert
        TextOf(page).Should().Contain($"<p id=\"log\">{string.Concat(Enumerable.Repeat("sent;", times))}</p>");
    }
}
