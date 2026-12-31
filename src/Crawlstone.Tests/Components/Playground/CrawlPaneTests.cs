using Crawlstone.Components.Playground;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Tests.Components.Playground.Support;

namespace Crawlstone.Tests.Components.Playground;

public class CrawlPaneTests : PlaygroundPageTestBase
{
    private static readonly Guid Job = new(7, 0, 0, new byte[8]);

    private IRenderedComponent<PlaygroundPage> RenderCrawl(string query = "") =>
        RenderPage($"?tab=crawl&url={Uri.EscapeDataString(Playground.Address)}{query}");

    private async Task<IRenderedComponent<PlaygroundPage>> StartCrawlAsync(string query = "")
    {
        var cut = RenderCrawl(query);
        cut.Submit();
        await Crawls.Arrived.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);

        return cut;
    }

    private async Task<IRenderedComponent<PlaygroundPage>> FailCrawlAsync(Exception failure, string query = "")
    {
        var cut = await StartCrawlAsync(query);
        Crawls.Fail(failure);
        await cut.WaitForElementAsync(".problem");

        return cut;
    }

    [Fact]
    public void Given_A_Link_With_A_Crawl_It_Fills_The_Fields_And_Starts_Nothing()
    {
        // Act
        var cut = RenderCrawl("&limit=20&onlyPaths=%5E%2Fdocs%2F");

        // Assert
        cut.Labelled("Start address").GetAttribute("value").Should().Be(Playground.Address);
        cut.Labelled("Most pages").GetAttribute("value").Should().Be("20");
        Crawls.Asked.Should().BeEmpty();
    }

    [Fact]
    public void Given_Wrong_Options_Of_The_Crawl_And_Its_Pages_Each_Field_Says_So_At_Once()
    {
        // Arrange
        var cut = RenderCrawl("&limit=20000&wait=soon&timeout=5");

        // Act
        cut.Submit();
        var problems = cut.FindAll(".form-field-error").Select(error => error.TextContent.Trim());

        // Assert
        problems.Should().BeEquivalentTo(
            "Enter a whole number.",
            "The timeout must be between 1000 and 300000 milliseconds.",
            "A crawl takes 1 to 10000 pages.");
    }

    [Fact]
    public async Task Given_A_Start_It_Asks_As_The_Signed_In_Person()
    {
        // Act
        await StartCrawlAsync("&limit=20&depth=2&onlyPaths=%5E%2Fdocs%2F&withoutPaths=%2Farchive%2F&mobile=true");
        var (request, caller) = Crawls.Asked[0];

        // Assert
        caller.Should().Be(new Caller(CallerKind.User, null, Person));
        request.Url.Should().Be(new Uri(Playground.Address));
        request.Limit.Should().Be(20);
        request.MaxDepth.Should().Be(2);
        request.IncludePaths.Should().Equal("^/docs/");
        request.ExcludePaths.Should().Equal("/archive/");
        request.Scrape.Browser.Mobile.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Started_Crawl_It_Leads_To_Its_Job()
    {
        // Arrange
        var cut = await StartCrawlAsync();

        // Act
        Crawls.Start(Job);

        // Assert
        await cut.WaitForAssertionAsync(() => Navigation.Uri.Should().EndWith($"/jobs/{Job}"));
    }

    [Fact]
    public async Task Given_More_Presses_Before_And_After_The_Start_There_Is_One_Crawl()
    {
        // Arrange
        var cut = await StartCrawlAsync();

        // Act
        cut.Submit();
        Crawls.Start(Job);
        await cut.WaitForAssertionAsync(() => Navigation.Uri.Should().EndWith($"/jobs/{Job}"));
        await cut.Find("form.bar").SubmitAsync();

        // Assert
        Crawls.Asked.Should().ContainSingle();
        cut.FindAll(".bar-cancel").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_No_Address_And_No_Number_Each_Field_Says_So_And_Nothing_Starts()
    {
        // Arrange
        var cut = RenderPage("?tab=crawl&limit=many");

        // Act
        await cut.Find("form.bar").SubmitAsync();
        var problems = cut.FindAll(".form-field-error").Select(error => error.TextContent.Trim());

        // Assert
        problems.Should().Equal("Enter an address, such as example.com.", "Enter a whole number.");
        cut.FindAll(".option-group").Should().BeEmpty();
        Crawls.Asked.Should().BeEmpty();
    }

    [Theory]
    [InlineData("limit", "Most pages")]
    [InlineData("includePaths[1]", "Only these paths")]
    [InlineData("scrape.request.country", "Country")]
    public async Task Given_A_Refusal_The_Message_Stands_At_Its_Field(string path, string label)
    {
        // Arrange
        var error = new CrawlstoneError(ErrorCode.InvalidRequest, Playground.Text)
        {
            Details = new Dictionary<string, string[]>
            {
                [path] = [Playground.Text]
            }
        };

        // Act
        var cut = await FailCrawlAsync(new CrawlstoneException(error));

        // Assert
        await cut.WaitForAssertionAsync(
            () => cut.Labelled(label).GetAttribute("aria-invalid").Should().Be("true"));
        cut.FindAll(".form-field-error").Should().ContainSingle();
    }

    [Fact]
    public async Task Given_An_Unexpected_Failure_It_Warns_That_The_Crawl_May_Run()
    {
        // Act
        var cut = await FailCrawlAsync(new InvalidOperationException(Playground.Secret));

        // Assert
        cut.Find(".problem").TextContent.Should().Contain("Look in the jobs list before you try again.");
        cut.Markup.Should().NotContain(Playground.Secret);
    }
}
