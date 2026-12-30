using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Dashboard.Playground.Addresses;
using Crawlstone.Dashboard.Playground.Drafts;
using Crawlstone.Tests.Components.Playground.Support;

namespace Crawlstone.Tests.Playground.Addresses;

public class PlaygroundAddressTests : UnitTestBase
{
    private PlaygroundTestData Playground => Data.Of<PlaygroundTestData>();

    [Fact]
    public void Given_Drafts_Of_Defaults_The_Address_Is_Bare()
    {
        // Act
        var scrape = Write(new ScrapeDraft());
        var search = Write(new SearchDraft());
        var crawl = Write(new CrawlDraft());

        // Assert
        scrape.Should().Be("playground");
        search.Should().Be("playground?tab=search");
        crawl.Should().Be("playground?tab=crawl");
    }

    [Fact]
    public void Given_Every_Option_Of_A_Scrape_The_Address_Brings_All_Back()
    {
        // Arrange
        var draft = new ScrapeDraft
        {
            Url = Playground.Address,
            FullPage = true,
            JsonPrompt = "Name & Preis",
            JsonSchema = "{ \"type\": \"object\" }",
            MainOnly = false,
            WaitMs = "250",
            Mobile = true,
            Fresh = true,
            Mode = BrowserMode.Always,
            WaitFor = ".preise > li",
            BlockAds = false,
            Proxy = ProxyUse.Never,
            Country = "at",
            Languages = "de-AT, en",
            Include = "main\n#a & b",
            Exclude = "nav",
            TimeoutMs = "9000",
            SkipTls = true,
            ParseDocuments = false,
            MaxPages = "3",
            Store = false
        };

        draft.Formats.UnionWith([ResultFormat.RawHtml, ResultFormat.Screenshot, ResultFormat.Json]);
        draft.Actions.Add(new ActionDraft(ActionKind.Click) { Selector = "button", Whole = true });
        draft.Actions.Add(new ActionDraft(ActionKind.Scroll) { Direction = ScrollDirection.Up, Whole = true });
        draft.Actions.Add(new ActionDraft(ActionKind.WaitFor) { Selector = "#da" });

        // Act
        var read = Read(Write(draft));

        // Assert
        read.Tab.Should().Be(PlaygroundTab.Scrape);
        read.Scrape.Should().BeEquivalentTo(draft);
    }

    [Fact]
    public void Given_Every_Option_Of_A_Search_The_Address_Brings_All_Back()
    {
        // Arrange
        var draft = new SearchDraft
        {
            Query = Playground.Query,
            Limit = "5",
            Range = SearchDraft.CustomRange,
            From = "2026-01-01",
            To = "2026-02-01",
            Country = "at",
            Language = "de",
            IncludeDomains = "a.example",
            ExcludeDomains = "b.example\nc.example",
            SafeSearch = true,
            TimeoutMs = "5000",
            ReadPages = true
        };

        draft.Sources.Add(SearchSource.News);

        // Act
        var read = Read(Write(draft));

        // Assert
        read.Tab.Should().Be(PlaygroundTab.Search);
        read.Search.Should().BeEquivalentTo(draft);
    }

    [Fact]
    public void Given_A_Crawl_With_Options_The_Address_Brings_All_Back()
    {
        // Arrange
        var draft = new CrawlDraft
        {
            Url = Playground.Address,
            Limit = "20",
            MaxDepth = "2",
            IncludePaths = "^/docs/\n^/blog/",
            ExcludePaths = "/archive/",
            Include = "main",
            Mobile = true
        };

        draft.Formats.Add(ResultFormat.Links);

        // Act
        var read = Read(Write(draft));

        // Assert
        read.Tab.Should().Be(PlaygroundTab.Crawl);
        read.Crawl.Should().BeEquivalentTo(draft);
    }

    [Fact]
    public void Given_Secrets_In_A_Scrape_None_Is_In_The_Address()
    {
        // Arrange
        var draft = new ScrapeDraft
        {
            Url = Playground.Address,
            Headers = $"Authorization: {Playground.Secret}"
        };

        draft.Actions.Add(new ActionDraft(ActionKind.Type) { Text = Playground.Secret, Selector = "#passwort" });
        draft.Actions.Add(new ActionDraft(ActionKind.Script) { Text = $"login('{Playground.Secret}')" });

        // Act
        var address = Write(draft);

        // Assert
        address.Should().NotContain(Playground.Secret);
        address.Should().Contain("passwort");
    }

    [Theory]
    [InlineData("https://anna:geheim@shop.example/")]
    [InlineData("anna:geheim@shop.example")]
    [InlineData(" geheim@shop.example")]
    public void Given_A_Password_In_The_Url_The_Url_Is_Not_In_The_Address(string url)
    {
        // Arrange
        var draft = new ScrapeDraft
        {
            Url = url
        };

        // Act
        var address = Write(draft);

        // Assert
        address.Should().Be("playground");
    }

    [Fact]
    public void Given_An_At_Sign_In_The_Path_The_Url_Is_In_The_Address()
    {
        // Arrange
        var draft = new ScrapeDraft
        {
            Url = "https://social.example/@anna"
        };

        // Act
        var read = Read(Write(draft));

        // Assert
        read.Scrape.Url.Should().Be(draft.Url);
    }

    [Fact]
    public void Given_More_Than_An_Address_Holds_It_Says_So_And_Leaves_The_Draft_Out()
    {
        // Arrange
        var draft = new ScrapeDraft
        {
            Url = Playground.Address,
            Include = new string('ä', 4_000)
        };

        // Act
        var address = new PlaygroundAddress(PlaygroundTab.Scrape, draft, new(), new()).Write(out var isComplete);

        // Assert
        isComplete.Should().BeFalse();
        address.Should().Be("playground");
    }

    [Theory]
    [InlineData("actions=nonsense")]
    [InlineData("actions=%5Bnull%5D")]
    [InlineData("actions=null")]
    [InlineData("actions=%5B%7B%22type%22%3A%22fly%22%7D%5D")]
    [InlineData("actions=%5B%7B%22type%22%3A%22click%22%2C%22selector%22%3Anull%7D%5D")]
    [InlineData("browser=17&proxy=&mobile=perhaps&fullPage")]
    public void Given_What_No_Field_Holds_The_Defaults_Stay(string query)
    {
        // Act
        var read = Read($"/playground?{query}");

        // Assert
        read.Scrape.Should().BeEquivalentTo(new ScrapeDraft());
    }

    private static string Write(ScrapeDraft draft) =>
        new PlaygroundAddress(PlaygroundTab.Scrape, draft, new(), new()).Write(out _);

    private static string Write(CrawlDraft draft) =>
        new PlaygroundAddress(PlaygroundTab.Crawl, new(), new(), draft).Write(out _);

    private static string Write(SearchDraft draft) =>
        new PlaygroundAddress(PlaygroundTab.Search, new(), draft, new()).Write(out _);

    private static PlaygroundAddress Read(string address) =>
        PlaygroundAddress.Read(new Uri(new Uri("https://crawlstone.example"), address));
}
