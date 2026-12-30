using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Dashboard.Playground.Drafts;
using Crawlstone.Tests.Components.Playground.Support;

namespace Crawlstone.Tests.Playground.Drafts;

public class ScrapeDraftTests : UnitTestBase
{
    private PlaygroundTestData Playground => Data.Of<PlaygroundTestData>();

    private static readonly ScrapeDraftValidator Validator = new();

    private ScrapeDraft Draft =>
        new()
        {
            Url = Playground.Address
        };

    [Fact]
    public void Given_An_Address_Alone_The_Request_Is_The_One_Of_The_Api()
    {
        // Arrange
        var draft = Draft;

        // Act
        var validation = Validator.Validate(draft);
        var request = draft.Read();

        // Assert
        validation.Errors.Should().BeEmpty();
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
        var request = draft.Read();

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
        var validation = Validator.Validate(draft);

        // Assert
        validation.ToDictionary().Keys.Should().BeEquivalentTo(
            "url", "formats", "browser.waitForMs", "request.timeoutMs", "documents.maxPages", "request.headers",
            "actions[0]");
    }

    [Theory]
    [InlineData("", "Enter how long to wait.")]
    [InlineData("1s", "Enter a whole number.")]
    public void Given_A_Wait_Without_A_Number_It_Says_So_And_Its_Address_Has_None(string typed, string problem)
    {
        // Arrange
        var draft = Draft;
        var wait = new ActionDraft(ActionKind.Wait) { Milliseconds = typed };
        draft.Actions.Add(wait);

        // Act
        var validation = Validator.Validate(draft);
        var read = ActionDraft.Of(wait.WithoutSecrets())!;

        // Assert
        validation.ToDictionary()["actions[0]"].Should().Equal(problem);
        read.Kind.Should().Be(ActionKind.Wait);
        read.Milliseconds.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Screenshot_Without_The_Browser_The_Mode_Is_Named()
    {
        // Arrange
        var draft = Draft;
        draft.Mode = BrowserMode.Never;
        draft.Formats.Add(ResultFormat.Screenshot);

        // Act
        var validation = Validator.Validate(draft);

        // Assert
        validation.ToDictionary().Keys.Should().Equal("browser.mode");
    }

    [Fact]
    public void Given_A_Half_Typed_Draft_Each_Broken_Text_Says_Why_And_Still_Reads()
    {
        // Arrange
        var draft = Draft;
        draft.JsonSchema = "{";
        draft.Headers = "Accept: a\naccept: b";
        draft.Formats.Add(ResultFormat.Json);

        // Act
        var validation = Validator.Validate(draft);
        var request = draft.Read();

        // Assert
        validation.ToDictionary().Keys.Should().BeEquivalentTo("json.schema", "request.headers");
        request.Request.Headers.Should().ContainSingle();
    }
}
