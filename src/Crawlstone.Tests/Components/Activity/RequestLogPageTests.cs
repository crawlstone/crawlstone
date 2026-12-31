using Crawlstone.Components.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Queries;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Tests.Components.Activity.Support;
using Crawlstone.Tests.Testing.Components;
using Crawlstone.Ui.DataDisplay.Code;
using Crawlstone.Ui.DataDisplay.Tables;
using Crawlstone.Ui.Forms.Filters;
using Crawlstone.Ui.Forms.Selects;
using Crawlstone.Ui.Overlays.Menus;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Components.Activity;

public class RequestLogPageTests : ActivityPageTestBase
{
    private const string Address = "https://shop.example/a?page=2";

    private static RequestRecord Record =>
        RequestRecords.Numbered(1) with
        {
            Target = Address,
            Host = "shop.example"
        };

    [Fact]
    public void Given_A_Request_Of_Minutes_Its_Duration_Reads_As_A_Person_Says_It()
    {
        // Arrange
        Log.Records.Add(Record with { DurationMs = 192_000 });

        // Act
        var cut = Render<RequestLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".data-table-body").TextContent.Should().Contain("3 min 12 s"));
    }

    [Theory]
    [InlineData(true, "Started")]
    [InlineData(false, "Succeeded")]
    public void Given_A_Job_That_Was_Taken_On_It_Only_Says_That_It_Started(bool hasStartedJob, string result)
    {
        // Arrange
        Log.Records.Add(Record with { Kind = RequestKind.Crawl, HasStartedJob = hasStartedJob });

        // Act
        var cut = Render<RequestLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".data-table-body .status-dot").TextContent.Trim().Should().Be(result));
    }

    [Fact]
    public void Given_Requests_Each_Shows_With_Its_Address()
    {
        // Arrange
        Log.Records.Add(Record);

        // Act
        var cut = Render<RequestLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".request-open").TextContent.Trim().Should().Be(Address));
    }

    [Fact]
    public async Task Given_A_Parsed_File_Its_Name_Is_No_Address()
    {
        // Arrange
        Log.Records.Add(Record with { Kind = RequestKind.Parse, Target = "pump.pdf", Host = null });
        var cut = Render<RequestLogPage>();
        cut.WaitForElement(".request-open");

        // Act
        await cut.Find(".request-open").ClickAsync();

        // Assert
        var target = cut.Find("dd.request-target");
        target.TextContent.Should().Be("pump.pdf");
        target.PreviousElementSibling!.TextContent.Should().Be("File");
    }

    [Fact]
    public void Given_A_Page_From_The_Cache_Its_Row_Says_So()
    {
        // Arrange
        Log.Records.Add(Record with { Fetch = new RequestFetch(200, FetchRung.Http, "hit", []) });

        // Act
        var cut = Render<RequestLogPage>();
        cut.WaitForElement(".request-open");

        // Assert
        cut.Find(".data-table-body td.request-wide").TextContent.Trim().Should().Be("From cache");
    }

    [Theory]
    [InlineData("""{"search":"Gr\u00F6\u00DFe","limit":5}""", "{\n  \"search\": \"Größe\",\n  \"limit\": 5\n}")]
    [InlineData("""{"search":"cut of…""", """{"search":"cut of…""")]
    public async Task Given_Options_They_Read_As_Indented_Lines_With_Their_Own_Letters(string options, string shown)
    {
        // Arrange
        Log.Records.Add(Record with { Options = options });
        var cut = Render<RequestLogPage>();
        cut.WaitForElement(".request-open");

        // Act
        await cut.Find(".request-open").ClickAsync();

        // Assert
        cut.FindComponent<CodeBlock>().Instance.Code.ReplaceLineEndings("\n").Should().Be(shown);
    }

    [Fact]
    public void Given_No_Request_It_Says_So_And_Offers_The_Playground()
    {
        // Act
        var cut = Render<RequestLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("No requests in this time range."));
        cut.Find(".empty-state a").GetAttribute("href").Should().Be("./playground");
    }

    [Fact]
    public void Given_Filters_Without_A_Match_It_Offers_To_Clear_Them()
    {
        // Arrange
        Services.GetRequiredService<NavigationManager>().NavigateTo("/request-log?host=shop.example");

        // Act
        var cut = Render<RequestLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("No requests match these filters."));
    }

    [Fact]
    public async Task Given_Filters_Just_Cleared_The_Next_One_Does_Not_Bring_Them_Back()
    {
        // Arrange
        var browser = new SlowNavigation("/request-log?range=all&outcome=failed&host=shop.example");
        Services.AddSingleton<NavigationManager>(browser);
        var cut = Render<RequestLogPage>();
        var next = cut
            .FindComponents<FilterInput>()
            .Select(field => field.Instance)
            .Single(field => field.Placeholder == "Address starts with");
        await cut.FindAll("button").First(button => button.TextContent.Trim() == "Clear filters").ClickAsync();

        // Act
        await cut.InvokeAsync(() => next.Filter!("docs"));
        await cut.InvokeAsync(browser.DeliverAll);

        // Assert
        browser.Shown.Should().Be("/request-log?range=all&q=docs");
    }

    [Fact]
    public void Given_A_Query_String_The_Log_Is_Asked_For_It()
    {
        // Arrange
        Services
            .GetRequiredService<NavigationManager>()
            .NavigateTo("/request-log?kind=search&outcome=failed&range=all&q=fence");

        // Act
        var cut = Render<RequestLogPage>();

        // Assert
        cut.WaitForAssertion(() => Log.Asked.Should().NotBeEmpty());
        Log.Asked[^1].Should().Be(new RequestFilter
        {
            Kind = RequestKind.Search,
            Outcome = RequestOutcome.Failed,
            Search = "fence"
        });
    }

    [Theory]
    [InlineData("kind=search&outcome=failed")]
    [InlineData("kind=SEARCH&outcome=Failed")]
    public void Given_A_Link_With_A_Type_And_A_Result_The_Filters_Show_Them(string query)
    {
        // Arrange
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/request-log?{query}");

        // Act
        var cut = Render<RequestLogPage>();

        // Assert
        cut.Find("[aria-label=Type] .select-value").TextContent.Should().Be("Search");
        cut.Find("[aria-label=Result] .select-value").TextContent.Should().Be("Failed");
    }

    [Fact]
    public async Task Given_A_Reason_And_No_Host_Each_Filter_Is_Named_And_Removable()
    {
        // Arrange
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/request-log?error=timeout&nohost=true");
        var cut = Render<RequestLogPage>();
        var chips = cut.FindAll(".request-filters button.button");
        var names = chips.Select(chip => chip.TextContent.Trim()).Take(2).ToList();

        // Act
        await chips[1].ClickAsync();

        // Assert
        names[0].Should().StartWith("Reason: Timed out");
        names[1].Should().StartWith("No host");
        navigation.Uri.Should().EndWith("/request-log?error=timeout");
    }

    [Fact]
    public void Given_A_Link_Without_A_Host_The_Log_Is_Asked_For_Those_Alone()
    {
        // Arrange
        Services.GetRequiredService<NavigationManager>().NavigateTo("/request-log?nohost=true");

        // Act
        var cut = Render<RequestLogPage>();

        // Assert
        cut.WaitForAssertion(() => Log.Asked.Should().NotBeEmpty());
        Log.Asked[^1].WithoutHost.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Request_Its_Copied_Id_Is_Said()
    {
        // Arrange
        Log.Records.Add(Record);
        JSInterop.SetupModule("./_content/Crawlstone.Ui/js/clipboard.js").Setup<bool>("writeText", _ => true).SetResult(true);
        var cut = Render<RequestLogPage>();
        cut.WaitForElement(".request-open");
        await cut.Find(".request-open").ClickAsync();

        // Act
        await cut.InvokeAsync(() => cut.FindComponent<DropdownMenu>().Instance.Items
            .OfType<DropdownMenuItem>()
            .Single()
            .OnSelect.InvokeAsync());

        // Assert
        Services.GetRequiredService<ToastService>().Toasts.Select(toast => toast.Title)
            .Should().Equal("Request ID copied");
    }

    [Fact]
    public void Given_A_Log_That_Loads_It_Shows_Skeletons()
    {
        // Arrange
        var release = new TaskCompletionSource();
        Log.Held = release.Task;

        // Act
        var cut = Render<RequestLogPage>();

        // Assert
        cut.Find("table").GetAttribute("aria-busy").Should().Be("true");
        release.SetResult();
    }

    [Fact]
    public async Task Given_Keys_That_Still_Load_The_Requests_Show_Without_Them()
    {
        // Arrange
        var release = new TaskCompletionSource();
        Log.HeldKeys = release.Task;
        Log.Records.Add(Record);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/request-log?kind=scrape");

        // Act
        var cut = Render<RequestLogPage>();
        var emptyAtFirst = cut.FindAll(".empty-state");
        await cut.WaitForElementAsync(".request-open", Timeouts.Render);
        await cut.InvokeAsync(release.SetResult);

        // Assert
        emptyAtFirst.Should().BeEmpty();
        Log.Asked.Should().ContainSingle();
        Log.Asked[0].Kind.Should().Be(RequestKind.Scrape);
    }

    [Fact]
    public void Given_A_Log_That_Cannot_Be_Read_It_Offers_To_Retry()
    {
        // Arrange
        Log.Failure = new InvalidOperationException("The database is away.");

        // Act
        var cut = Render<RequestLogPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".data-table-message button").TextContent.Should().Contain("Try again"));
    }

    [Fact]
    public async Task Given_A_Row_Its_Details_Open()
    {
        // Arrange
        Log.Records.Add(Record with
        {
            ErrorCode = "timeout",
            ErrorMessage = "No answer in time."
        });

        var cut = Render<RequestLogPage>();
        cut.WaitForElement(".request-open");

        // Act
        await cut.Find(".request-open").ClickAsync();

        // Assert
        cut.Find(".sheet-title").TextContent.Should().Be(Address);
        cut.Find(".sheet-body").TextContent.Should().Contain("No answer in time.");
        cut.Find(".request-target").TextContent.Should().Be(Address);
        cut.Find(".sheet-close").HasAttribute("autofocus").Should().BeTrue();
        cut.Find(".request-playground").GetAttribute("href").Should().StartWith("./playground?url=https%3A");
    }

    [Fact]
    public async Task Given_A_Request_A_Model_Read_Its_Details_Say_The_Tokens()
    {
        // Arrange
        Log.Records.Add(Record with { Tokens = new ModelUsage(12_400, 310) });
        var cut = Render<RequestLogPage>();
        cut.WaitForElement(".request-open");

        // Act
        await cut.Find(".request-open").ClickAsync();

        // Assert
        cut.Find(".request-tokens").TextContent.Should().Be("12,400 read, 310 written");
    }

    [Fact]
    public async Task Given_A_Request_Without_A_Model_Its_Details_Say_Nothing_Of_Tokens()
    {
        // Arrange
        Log.Records.Add(Record);
        var cut = Render<RequestLogPage>();
        cut.WaitForElement(".request-open");

        // Act
        await cut.Find(".request-open").ClickAsync();

        // Assert
        cut.Find(".request-facts").TextContent.Should().NotContainAny("tokens", "traffic");
    }

    [Theory]
    [InlineData(640, "640 bytes")]
    [InlineData(84_300, "84 KB")]
    [InlineData(2_340_000, "2.3 MB")]
    public async Task Given_A_Request_Through_A_Proxy_Its_Details_Say_The_Traffic(long bytes, string expected)
    {
        // Arrange
        Log.Records.Add(Record with { ProxyBytes = bytes });
        var cut = Render<RequestLogPage>();
        cut.WaitForElement(".request-open");

        // Act
        await cut.Find(".request-open").ClickAsync();

        // Assert
        cut.Find(".request-traffic").TextContent.Should().Be(expected);
    }

    [Fact]
    public async Task Given_New_Requests_They_Are_Offered_And_The_Rows_Stay()
    {
        // Arrange
        Log.Records.Add(Record);
        var cut = Render<RequestLogPage>();
        cut.WaitForElement(".request-open");
        Log.Newer = 12;
        var asked = Log.Asked.Count;

        // Act
        Feed.Publish(new LiveUpdate(LiveTopics.Requests));
        Feed.Publish(new LiveUpdate(LiveTopics.Requests));
        await cut.InvokeAsync(() => Clock.Advance(TimeSpan.FromMilliseconds(500)));

        // Assert
        cut.WaitForAssertion(() => cut.Offer().Should().Be("Show 12 new requests"), Timeouts.Render);
        Log.Asked.Count.Should().Be(asked);
    }

    [Fact]
    public async Task Given_Steady_Traffic_While_The_First_Page_Loads_It_Loads_Once_And_Shows()
    {
        // Arrange
        var release = new TaskCompletionSource();
        Log.Held = release.Task;
        Log.Records.Add(Record);
        var cut = Render<RequestLogPage>();

        // Act
        await PublishAsync(cut);
        await PublishAsync(cut);
        release.SetResult();
        await cut.WaitForElementAsync(".request-open", Timeouts.Render);

        // Assert
        Log.Asked.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_News_While_The_First_Page_Loads_It_Is_Counted_Once_The_Page_Shows()
    {
        // Arrange
        var release = new TaskCompletionSource();
        Log.Held = release.Task;
        Log.Records.Add(Record);
        Log.Newer = 2;
        var cut = Render<RequestLogPage>();
        await PublishAsync(cut);

        // Act
        release.SetResult();
        await cut.WaitForElementAsync(".request-open", Timeouts.Render);
        await cut.InvokeAsync(() => Clock.Advance(TimeSpan.FromMilliseconds(500)));

        // Assert
        cut.WaitForAssertion(() => cut.Offer().Should().Be("Show 2 new requests"), Timeouts.Render);
    }

    [Fact]
    public async Task Given_An_Empty_Filter_News_That_Does_Not_Match_Leaves_It_As_It_Is()
    {
        // Arrange
        var cut = Render<RequestLogPage>();
        await cut.WaitForElementAsync(".empty-state", Timeouts.Render);
        var renders = cut.FindComponent<DataTable<RequestRecord>>().RenderCount;

        // Act
        await PublishAsync(cut);
        await PublishAsync(cut);
        await cut.WaitForStateAsync(() => Log.Counted.Count == 2, Timeouts.Render);

        // Assert
        Log.Asked.Should().ContainSingle();
        cut.FindComponent<DataTable<RequestRecord>>().RenderCount.Should().Be(renders);
    }

    [Fact]
    public async Task Given_An_Empty_Filter_News_That_Matches_Shows_At_Once()
    {
        // Arrange
        var cut = Render<RequestLogPage>();
        await cut.WaitForElementAsync(".empty-state", Timeouts.Render);
        Log.Records.Add(Record);
        Log.Newer = 1;

        // Act
        await PublishAsync(cut);

        // Assert
        await cut.WaitForElementAsync(".request-open", Timeouts.Render);
        cut.FindAll("[role=status] button").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Log_That_Cannot_Be_Read_News_Leaves_The_Retry_To_The_Reader()
    {
        // Arrange
        Log.Failure = new InvalidOperationException("The database is away.");
        var cut = Render<RequestLogPage>();
        await cut.WaitForElementAsync(".data-table-message button", Timeouts.Render);

        // Act
        await PublishAsync(cut);
        await PublishAsync(cut);

        // Assert
        Log.Asked.Should().ContainSingle();
        cut.Find(".data-table-message button").TextContent.Should().Contain("Try again");
    }

    [Fact]
    public async Task Given_News_While_The_New_Requests_Load_The_Button_Stays_Away()
    {
        // Arrange
        Log.Records.Add(Record);
        Log.Newer = 3;
        var cut = Render<RequestLogPage>();
        await cut.WaitForElementAsync(".request-open", Timeouts.Render);
        await PublishAsync(cut);
        await cut.WaitForElementAsync("[role=status] button", Timeouts.Render);

        var release = new TaskCompletionSource();
        Log.Held = release.Task;

        // Act
        var clickTask = cut.Find("[role=status] button").ClickAsync();
        await PublishAsync(cut);
        var offersWhileLoading = cut.FindAll("[role=status] button");
        Log.Newer = 0;
        release.SetResult();
        await clickTask;
        await cut.WaitForElementAsync(".request-open", Timeouts.Render);

        // Assert
        offersWhileLoading.Should().BeEmpty();
        cut.FindAll("[role=status] button").Should().BeEmpty();
        Log.Asked.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_A_Change_Of_Filter_While_News_Is_Counted_It_Offers_None_Of_The_Old_Filters()
    {
        // Arrange
        var release = new TaskCompletionSource();
        Log.Records.Add(Record);
        Log.HeldCount = release.Task;
        Log.Newer = 3;
        var cut = Render<RequestLogPage>();
        await cut.WaitForElementAsync(".request-open", Timeouts.Render);
        await PublishAsync(cut);
        await cut.WaitForStateAsync(() => Log.Counted.Count == 1, Timeouts.Render);

        // Act
        Services.GetRequiredService<NavigationManager>().NavigateTo("/request-log?host=shop.example");
        await cut.WaitForStateAsync(() => Log.Asked.Count == 2, Timeouts.Render);
        await cut.InvokeAsync(release.SetResult);

        // Assert
        cut.FindAll("[role=status] button").Should().BeEmpty();
    }

    // One update and the wait after which the page looks at it
    private Task PublishAsync(IRenderedComponent<RequestLogPage> cut) =>
        cut.InvokeAsync(() =>
        {
            Feed.Publish(new LiveUpdate(LiveTopics.Requests));
            Clock.Advance(TimeSpan.FromMilliseconds(500));
        });
}
