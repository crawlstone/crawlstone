using Bunit.TestDoubles;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Tests.Features.Playground.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Features.Playground.Pages;

public class SearchPaneTests : PlaygroundPageTestBase
{
    [Fact]
    public void Given_No_Search_Yet_It_Says_What_To_Do()
    {
        // Act
        var cut = RenderPage("?tab=search");

        // Assert
        cut.Find(".empty-state").TextContent.Should().Contain("Search the web");
    }

    [Fact]
    public async Task Given_Hits_Each_Shows_With_A_Link_That_Opens_Apart()
    {
        // Arrange
        Searcher.Result = Searcher.Result with
        {
            Web = [Playground.Hit]
        };

        // Act
        var cut = await SearchAsync();
        var link = cut.Find(".found-hits a");

        // Assert
        link.TextContent.Should().Be(Playground.Title);
        link.GetAttribute("href").Should().Be(Playground.Address);
        link.GetAttribute("rel").Should().Be("noopener noreferrer");
        cut.Find(".found").TextContent.Should().Contain("Found by SearXNG");
    }

    [Fact]
    public async Task Given_No_Hit_It_Says_So()
    {
        // Act
        var cut = await SearchAsync();

        // Assert
        cut.Find(".found .empty-state").TextContent.Should().Contain("Nothing found.");
    }

    [Fact]
    public async Task Given_Two_Sources_Each_Has_A_Tab()
    {
        // Act
        var cut = await SearchAsync("&sources=web,news");
        var tabs = cut.FindAll(".found [role=tab]").Select(tab => tab.TextContent.Trim());

        // Assert
        tabs.Should().Equal("Web", "News");
        Searcher.Asked[0].Sources.Should().Equal(SearchSource.Web, SearchSource.News);
    }

    [Fact]
    public async Task Given_No_Provider_It_Leads_To_The_Settings()
    {
        // Arrange
        Searcher.Failure = new CrawlstoneException(new CrawlstoneError(ErrorCode.SearchUnavailable, Playground.Text));

        // Act
        var cut = await SearchAsync();

        // Assert
        cut.Find(".problem p").TextContent.Should().Be($"{Playground.Text}.");
        cut.Find(".problem a").GetAttribute("href").Should().Be("/settings/search");
    }

    [Fact]
    public async Task Given_Failed_Providers_It_Says_Only_What_Heading_And_Link_Do_Not()
    {
        // Arrange
        const string reason = "SearXNG did not answer.";
        var message = $"Search is unavailable. {reason} Check the search settings.";
        Searcher.Failure = new CrawlstoneException(new CrawlstoneError(ErrorCode.SearchUnavailable, message));

        // Act
        var cut = await SearchAsync();

        // Assert
        cut.Find(".problem h2").TextContent.Should().Be("Search unavailable");
        cut.Find(".problem p").TextContent.Should().Be(reason);
        cut.Find(".problem a").GetAttribute("href").Should().Be("/settings/search");
    }

    [Fact]
    public async Task Given_A_Scraped_Hit_Its_Page_Opens_In_A_Sheet()
    {
        // Arrange
        Searcher.Result = Searcher.Result with
        {
            Web = [Playground.Hit with { Page = Playground.Result }]
        };
        var cut = await SearchAsync("&pages=true");

        // Act
        await cut.Button("Show page").ClickAsync();

        // Assert
        Searcher.Asked[0].Scrape.Should().NotBeNull();
        cut.Find("dialog .scraped h2").TextContent.Should().Be(Playground.Title);
    }

    [Fact]
    public async Task Given_A_Hit_To_Scrape_The_Other_Tab_Has_Its_Address()
    {
        // Arrange
        Searcher.Result = Searcher.Result with
        {
            Web = [Playground.Hit]
        };
        var cut = await SearchAsync();

        // Act
        await cut.Button("Scrape this page").ClickAsync();
        var history = Services.GetRequiredService<BunitNavigationManager>().History;

        // Assert
        cut.Labelled("Address").GetAttribute("value").Should().Be(Playground.Address);
        FocusedLast.Should().Be(".bar input");
        history.First().Options.ReplaceHistoryEntry.Should().BeFalse();
        Scraper.Asked.Should().BeEmpty();
    }
}
