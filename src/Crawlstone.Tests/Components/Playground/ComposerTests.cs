using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Tests.Components.Playground.Support;

namespace Crawlstone.Tests.Components.Playground;

// The card of a request: its formats, its options and how they give way to a run
public class ComposerTests : PlaygroundPageTestBase
{
    [Fact]
    public async Task Given_No_Option_Set_They_Are_Closed_Until_Asked_For()
    {
        // Arrange
        var cut = RenderPage();
        var closed = cut.FindAll(".option-group").Count;

        // Act
        await cut.Button("Options").ClickAsync();
        var groups = cut.FindAll(".option-group h2").Select(heading => heading.TextContent.Trim());

        // Assert
        closed.Should().Be(0);
        groups.Should().Equal("Page", "Cache", "Request", "Content");
        cut.Button("Options").GetAttribute("aria-expanded").Should().Be("true");
    }

    [Fact]
    public async Task Given_Options_That_Differ_The_Button_Counts_Them()
    {
        // Arrange
        var cut = RenderPage("?mobile=true&wait=250");

        // Act
        await cut.Labelled("Headers").InputAsync("Accept: text/html");

        // Assert
        cut.Find(".bar-options").TextContent.Trim().Should().Be("Options, 3 set");
    }

    [Fact]
    public async Task Given_A_Reset_The_Options_Are_At_Their_Defaults_And_The_Rest_Stays()
    {
        // Arrange
        var cut = RenderPage($"?url={Uri.EscapeDataString(Playground.Address)}&formats=links&mainOnly=false&wait=250");
        await cut.Labelled("Headers").InputAsync("Accept: text/html");

        // Act
        await cut.Button("Reset options").ClickAsync();

        // Assert
        cut.Labelled("Main content only").GetAttribute("aria-checked").Should().Be("true");
        cut.Labelled("Wait after loading (ms)").GetAttribute("value").Should().BeNullOrEmpty();
        cut.Labelled("Address").GetAttribute("value").Should().Be(Playground.Address);
        cut.Find(".bar-options").TextContent.Trim().Should().Be("Options");
        cut.Chosen().Should().Equal("Links");
        FocusedLast.Should().Be(".bar-options");
    }

    [Fact]
    public async Task Given_A_Run_The_Options_Make_Room_For_Its_Result()
    {
        // Act
        var cut = await StartScrapeAsync("&mobile=true");

        // Assert
        cut.FindAll(".option-group").Should().BeEmpty();
        cut.Find(".bar-options").TextContent.Trim().Should().Be("Options, 1 set");
        Scraper.Asked[0].Request.Browser.Mobile.Should().BeTrue();
    }

    [Fact]
    public async Task Given_Options_Closed_Over_An_Error_The_Next_Refusal_Opens_Them_Again()
    {
        // Arrange
        var cut = RenderPage($"?url={Uri.EscapeDataString(Playground.Address)}&wait=abc");
        await cut.Find("form.bar").SubmitAsync();
        await cut.Find(".bar-options").ClickAsync();
        var closed = cut.FindAll(".option-group").Count;

        // Act
        await cut.Find("form.bar").SubmitAsync();

        // Assert
        closed.Should().Be(0);
        cut.Labelled("Wait after loading (ms)").GetAttribute("aria-invalid").Should().Be("true");
        Scraper.Asked.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Result_A_Change_Of_Tab_And_Back_Leaves_The_Options_Closed()
    {
        // Arrange
        var cut = await FailAsync(new InvalidOperationException(), "&mobile=true");

        // Act
        await cut.FindAll("[role=tab]").First(tab => tab.TextContent.Trim() == "Search").ClickAsync();
        await cut.FindAll("[role=tab]").First(tab => tab.TextContent.Trim() == "Scrape").ClickAsync();

        // Assert
        cut.Find(".bar-options").TextContent.Trim().Should().Be("Options, 1 set");
        cut.FindAll(".option-group").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Chosen_Format_It_Is_Marked_And_Asked_For()
    {
        // Arrange
        var cut = RenderPage($"?url={Uri.EscapeDataString(Playground.Address)}");

        // Act
        await cut.Button("Links").ClickAsync();
        await cut.Button("Markdown").ClickAsync();
        cut.Submit();
        await Scraper.Arrived.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);

        // Assert
        cut.Chosen().Should().Equal("Links");
        Scraper.Asked[0].Request.Formats.Should().Equal(new LinksFormat());
    }

    [Fact]
    public async Task Given_No_Format_It_Says_So_At_The_Formats()
    {
        // Arrange
        var cut = RenderPage($"?url={Uri.EscapeDataString(Playground.Address)}");
        await cut.Button("Markdown").ClickAsync();

        // Act
        await cut.Find("form.bar").SubmitAsync();

        // Assert
        cut.Find(".chips-error").TextContent.Should().Be("Choose at least one format.");
        cut.FindAll("[role=checkbox][aria-invalid=true]").Should().HaveCount(8);
        Scraper.Asked.Should().BeEmpty();
    }
}
