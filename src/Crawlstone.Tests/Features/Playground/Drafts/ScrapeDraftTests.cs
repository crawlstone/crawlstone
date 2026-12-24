using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Features.Playground.Drafts;
using Crawlstone.Tests.Features.Playground.Support;

namespace Crawlstone.Tests.Features.Playground.Drafts;

public class ScrapeDraftTests : UnitTestBase
{
    private PlaygroundTestData Playground => Data.Of<PlaygroundTestData>();

    private ScrapeDraft Draft =>
        new()
        {
            Url = Playground.Address
        };

    [Fact]
    public void Given_An_Address_Alone_The_Request_Is_The_One_Of_The_Api()
    {
        // Arrange
        var problems = new DraftProblems();

        // Act
        var request = Draft.Read(problems);

        // Assert
        problems.ByField.Should().BeEmpty();
        request.Should().BeEquivalentTo(new ScrapeRequest
        {
            Url = new Uri(Playground.Address)
        });
    }

    [Fact]
    public void Given_Actions_The_Request_Has_Them_In_Their_Order()
    {
        // Arrange
        var draft = Draft;
        draft.Actions.Add(new ActionDraft(ActionKind.Type) { Text = " a ", Selector = " #feld " });
        draft.Actions.Add(new ActionDraft(ActionKind.Press) { Text = "Enter" });
        draft.Actions.Add(new ActionDraft(ActionKind.Wait) { Milliseconds = "300" });

        // Act
        var request = draft.Read(new DraftProblems());

        // Assert
        request.Browser.Actions.Should().Equal(
            new TypeAction { Text = " a ", Selector = "#feld" },
            new PressAction { Key = "Enter" },
            new WaitAction { Milliseconds = 300 }
        );
    }

    [Fact]
    public void Given_Empty_And_Wrong_Fields_Each_Is_Named()
    {
        // Arrange
        var problems = new DraftProblems();
        var draft = new ScrapeDraft
        {
            WaitMs = "soon",
            TimeoutMs = "-1",
            MaxPages = "1.5",
            Headers = "Accept"
        };

        draft.Formats.Clear();
        draft.Actions.Add(new ActionDraft(ActionKind.Click));

        // Act
        draft.Read(problems);

        // Assert
        problems.ByField.Keys.Should().BeEquivalentTo(
            "url", "formats", "browser.waitForMs", "request.timeoutMs", "documents.maxPages", "request.headers",
            "actions[0]");
    }

    [Theory]
    [InlineData("", "Enter how long to wait.")]
    [InlineData("1s", "Enter a whole number.")]
    public void Given_A_Wait_Without_A_Number_It_Says_So_And_Its_Address_Has_None(string typed, string problem)
    {
        // Arrange
        var problems = new DraftProblems();
        var wait = new ActionDraft(ActionKind.Wait) { Milliseconds = typed };

        // Act
        wait.Read(problems, "field");
        var read = ActionDraft.Of(wait.WithoutSecrets())!;

        // Assert
        problems.ByField["field"].Should().Be(problem);
        read.Kind.Should().Be(ActionKind.Wait);
        read.Milliseconds.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Screenshot_Without_The_Browser_The_Mode_Is_Named()
    {
        // Arrange
        var problems = new DraftProblems();
        var draft = Draft;
        draft.Mode = BrowserMode.Never;
        draft.Formats.Add(ResultFormat.Screenshot);

        // Act
        draft.Read(problems);

        // Assert
        problems.ByField.Keys.Should().Equal("browser.mode");
    }
}
