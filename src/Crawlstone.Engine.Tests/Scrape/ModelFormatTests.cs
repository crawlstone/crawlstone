using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Places;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Endpoints;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Scrape.Runs;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Extraction.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Scrape;

public class ModelFormatTests(ModelFixture fixture) : TestBase(fixture), IClassFixture<ModelFixture>
{
    private const string PriceAnswer = """{"price":12}""";

    private static Caller Job => new(CallerKind.Job, null, "Crawl");

    private static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    private static JsonFormat Price => new()
    {
        Schema = ExtractorBench.Schema("""{"properties":{"price":{"type":"integer"}},"required":["price"]}""")
    };

    private ScrapingTestData Scraping => Data.Of<ScrapingTestData>();

    private ExtractionTestData Extraction => Data.Of<ExtractionTestData>();

    private ScriptedChatClient Model => ((ModelFixture)Fixture).ModelFor(Scraping.Text);

    private IScraper Scraper => Host.Services.GetRequiredService<IScraper>();

    private ModelPlaces Places => Host.Services.GetRequiredService<ModelPlaces>();

    private LlmOptions Options => Host.Services.GetRequiredService<IOptionsMonitor<LlmOptions>>().CurrentValue;

    [Fact]
    public async Task The_Api_Answers_With_The_Models_Json()
    {
        // Arrange
        Model.Says(PriceAnswer);
        var formats = new[] { new { type = "json", prompt = Extraction.Prompt } };
        var body = new { url = NewSite().Url("/"), formats };
        var key = await Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Scraping.Text), Member, Ct);

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Json(body).ToUrl(PostScrapeEndpoint.Route);
            scenario.WithBearer(key.Secret);
        });

        // Assert
        var page = JsonNode.Parse(result.ReadAsText())!;
        page["json"]!["price"]!.GetValue<int>().Should().Be(12);
        Model.Calls[0].Instructions.Should().Contain(Extraction.Prompt);
    }

    [Fact]
    public async Task Given_Only_Json_The_Model_Reads_Markdown_Nobody_Gets()
    {
        // Arrange
        Model.Says(PriceAnswer);

        // Act
        var result = await ScrapeAsync(NewSite(), Price);

        // Assert
        Model.Calls[0].Page.Should().Contain($"# {Scraping.Title}");
        result.Markdown.Should().BeNull();
        result.Warnings.Should().BeEmpty();
        result.Json!.Value.GetRawText().Should().Be(PriceAnswer);
    }

    [Fact]
    public async Task Given_A_Question_And_Highlights_Each_Has_Its_Own_Field()
    {
        // Arrange
        Model.Says(Extraction.Summary);
        var question = new QuestionFormat { Question = Extraction.Prompt };

        // Act
        var answered = await ScrapeAsync(NewSite(), question);
        Model.Says(Extraction.Markdown);
        var highlighted = await ScrapeAsync(NewSite(), new HighlightsFormat { Query = Extraction.Prompt });

        // Assert
        answered.Answer.Should().Be(Extraction.Summary);
        answered.Markdown.Should().BeNull();
        highlighted.Highlights.Should().Be(Extraction.Markdown);
        highlighted.Answer.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Summary_Beside_Markdown_Both_Are_There()
    {
        // Arrange
        Model.Says(Extraction.Summary);

        // Act
        var result = await ScrapeAsync(NewSite(), new MarkdownFormat(), new SummaryFormat());

        // Assert
        result.Summary.Should().Be(Extraction.Summary);
        result.Markdown.Should().Contain(Scraping.Text);
    }

    [Fact]
    public async Task Given_A_File_The_Model_Reads_It_Like_A_Page()
    {
        // Arrange
        var body = Encoding.UTF8.GetBytes(Scraping.Page);
        var request = new ScrapeRequest
        {
            Url = UploadedFile.Address,
            File = new UploadedFile("a.html", "text/html", () => new MemoryStream(body)),
            Formats = [Price, new SummaryFormat()]
        };
        Model.SaysAmong(2, PriceAnswer).SaysAmong(2, PriceAnswer);

        // Act
        var result = await Scraper.ScrapeAsync(request, Member, Ct);
        var record = await Host.WaitForRecordAsync(result.Id, Ct);

        // Assert
        result.Json!.Value.GetRawText().Should().Be(PriceAnswer);
        result.Summary.Should().Be(PriceAnswer);
        record.Kind.Should().Be(RequestKind.Parse);
        record.Tokens.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_Every_Slot_Taken_A_File_Waits_Unopened()
    {
        // Arrange
        var isOpened = false;
        var file = new UploadedFile("a.txt", "text/plain", Open);
        var request = new ScrapeRequest
        {
            Url = UploadedFile.Address,
            File = file
        };
        var slots = await TakeEverySlotAsync();

        // Act
        var scrape = Scraper.ScrapeAsync(request, Member, Ct);
        var wasOpened = isOpened;
        slots.ForEach(slot => slot.Dispose());
        await scrape;

        // Assert
        wasOpened.Should().BeFalse();
        isOpened.Should().BeTrue();

        Stream Open()
        {
            isOpened = true;
            return new MemoryStream([65]);
        }
    }

    [Fact]
    public async Task Given_A_Page_From_The_Cache_The_Model_Is_Asked_Again()
    {
        // Arrange
        var site = NewSite();
        Model.Says(PriceAnswer).Says("""{"price":13}""");

        // Act
        await ScrapeAsync(site, Price);
        var second = await ScrapeAsync(site, Price);

        // Assert
        site.Requests.Where(request => request.Path == "/").Should().ContainSingle();
        second.Fetch.Cache.Should().Be(CacheStatus.Hit);
        second.Json!.Value.GetProperty("price").GetInt32().Should().Be(13);
    }

    [Fact]
    public async Task Given_A_Failed_Model_The_Rest_Of_The_Page_Is_There_With_A_Warning()
    {
        // Arrange
        Model.Fails(ProviderFailure.Of(401));

        // Act
        var result = await ScrapeAsync(NewSite(), new MarkdownFormat(), Price);

        // Assert
        result.Json.Should().BeNull();
        result.Markdown.Should().Contain(Scraping.Text);
        result.Warnings.Should().Equal("There is no `json`: The model provider refused the key.");
    }

    [Fact]
    public async Task Given_A_Model_That_Hangs_The_Rest_Of_The_Page_Still_Comes_In_Time()
    {
        // Arrange
        Model.Hangs();
        var request = RequestOf(NewSite(), new MarkdownFormat(), new SummaryFormat()) with
        {
            Request = new RequestOptions { TimeoutMs = 3_000 }
        };

        // Act
        var result = await Scraper.ScrapeAsync(request, Member, Ct);

        // Assert
        result.Markdown.Should().Contain(Scraping.Text);
        result.Warnings.Should().ContainSingle(warning => warning.Contains("did not answer within"));
        result.TimedOutFormats.Should().Equal("summary");
    }

    [Fact]
    public async Task Given_Nothing_But_A_Failed_Format_The_Request_Fails_With_Its_Error()
    {
        // Arrange
        var site = NewSite();
        Model.Says("no").Says("no");

        // Act
        var act = () => ScrapeAsync(site, Price);

        // Assert
        await act.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        var record = await Host.WaitForRecordOfHostAsync(site.Name, Ct);
        record.Tokens!.Input.Should().Be(200);
    }

    [Fact]
    public async Task Given_Two_Formats_Of_A_Model_One_Of_Them_Is_Enough()
    {
        // Arrange
        Model.Fails(ProviderFailure.Of(401)).Says(PriceAnswer);

        // Act
        var result = await ScrapeAsync(NewSite(), new SummaryFormat(), Price);

        // Assert
        result.Summary.Should().BeNull();
        result.Json.Should().NotBeNull();
        result.Warnings.Should().ContainSingle(warning => warning.Contains("`summary`"));
    }

    [Fact]
    public async Task Given_Two_Formats_Of_A_Model_Both_Are_Written_At_Once()
    {
        // Arrange
        Model.SaysAmong(2, PriceAnswer).SaysAmong(2, PriceAnswer);

        // Act
        var result = await ScrapeAsync(NewSite(), new SummaryFormat(), Price);

        // Assert
        result.Summary.Should().Be(PriceAnswer);
        result.Json.Should().NotBeNull();
        result.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Page_Too_Long_For_The_Model_It_Is_Told_Once()
    {
        // Arrange
        var words = string.Concat(Enumerable.Repeat("<p>Ein Brett aus Zirbenholz, frisch gehobelt.</p>", 6_000));
        var page = Scraping.Page.Replace("</h1>", $"</h1><p>{Scraping.Text}</p>{words}");
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(page));
        Model.Says(PriceAnswer).Says(PriceAnswer);

        // Act
        var result = await ScrapeAsync(site, new SummaryFormat(), Price);

        // Assert
        result.Warnings.Should().ContainSingle(warning => warning.Contains("longer than the language model may read"));
    }

    [Fact]
    public async Task Given_A_Page_Of_A_Job_A_Failed_Format_Leaves_It_Its_Links()
    {
        // Arrange
        var site = NewSite();
        Model.Fails(ProviderFailure.Of(401));

        // Act
        var result = await Scraper.ScrapeAsync(RequestOf(site, Price), Job, Ct);

        // Assert
        result.Json.Should().BeNull();
        result.DiscoveredLinks.Should().Contain(site.Url("/next"));
        result.Warnings.Should().Equal("There is no `json`: The model provider refused the key.");
    }

    [Fact]
    public async Task Given_Actions_That_Ran_A_Failed_Model_Is_No_Error_A_Client_Repeats()
    {
        // Arrange
        var request = RequestOf(NewSite(), Price) with
        {
            Browser = new BrowserOptions { Actions = [new PressAction { Key = "Enter" }] }
        };
        Model.Fails(ProviderFailure.Of(401));

        // Act
        var act = () => Scraper.ScrapeAsync(request, Member, Ct);

        // Assert
        await act.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        Model.Calls.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_An_Invalid_Schema_The_Page_Is_Not_Visited()
    {
        // Arrange
        var site = NewSite();
        var circular = new JsonFormat { Schema = ExtractorBench.Schema("""{"$ref":"#"}""") };

        // Act
        var act = () => ScrapeAsync(site, circular);

        // Assert
        await act.Assert.FailsWithAsync(ErrorCode.InvalidRequest);
        site.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task The_Record_Counts_The_Tokens_And_Holds_No_Answer()
    {
        // Arrange
        Model.Says($$"""{"price":12,"note":"{{Extraction.Summary}}"}""");

        // Act
        var result = await ScrapeAsync(NewSite(), Price);
        var record = await Host.WaitForRecordAsync(result.Id, Ct);

        // Assert
        record.Tokens!.Input.Should().Be(100);
        record.Tokens.Output.Should().Be(10);
        JsonSerializer.Serialize(record).Should().NotContain(Extraction.Summary);
    }

    [Fact]
    public async Task Given_A_Page_Of_A_Job_Its_Record_Counts_The_Fetch_And_The_Tokens()
    {
        // Arrange
        Model.Says(PriceAnswer);

        // Act
        var result = await Scraper.ScrapeAsync(RequestOf(NewSite(), Price), Job, Ct);
        var record = await Host.WaitForRecordAsync(result.Id, Ct);

        // Assert
        record.CallerKind.Should().Be(CallerKind.Job);
        record.Tokens!.Input.Should().Be(100);
        record.Fetch!.Rung.Should().Be(FetchRung.Http);
        record.Outcome.Should().Be(RequestOutcome.Succeeded);
    }

    [Fact]
    public async Task Given_A_Model_At_Work_Its_Scrape_Holds_No_Slot_Any_More()
    {
        // Arrange
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Model.AlwaysSays(PriceAnswer, gate.Task);
        var scrape = ScrapeAsync(NewSite(), Price);
        await Model.WaitForCallsAsync(1, Ct);

        // Act
        var running = Host.Services.GetRequiredService<ScrapesInProgress>().Count;
        var slots = await TakeEverySlotAsync();
        slots.ForEach(slot => slot.Dispose());
        gate.SetResult();
        var result = await scrape;

        // Assert
        running.Should().Be(0);
        result.Json.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_No_Place_At_The_Model_In_Time_The_Rest_Of_The_Page_Is_There_With_A_Warning()
    {
        // Arrange
        var time = new FakeTimeProvider();
        var impatient = ActivatorUtilities.CreateInstance<Scraper>(Host.Services, new NetworkClock(time));
        var places = await TakeEveryPlaceAsync();
        var request = RequestOf(NewSite(), new MarkdownFormat(), Price);
        var scrape = impatient.ScrapeAsync(request, Member, Ct);
        await WaitForCallerAsync();

        // Act
        time.Advance(TimeSpan.FromMilliseconds(request.Request.TimeoutMs * 0.97));
        var result = await scrape;
        places.ForEach(place => place.Dispose());

        // Assert
        Model.Calls.Should().BeEmpty();
        result.Markdown.Should().Contain(Scraping.Text);
        result.Warnings.Should().ContainSingle(warning => warning.Contains("busy with other pages"));
        Places.CallersWaiting.Should().Be(0);
    }

    [Fact]
    public async Task Given_Only_Json_And_No_Place_At_The_Model_In_Time_The_Scrape_Times_Out()
    {
        // Arrange
        var time = new FakeTimeProvider();
        var impatient = ActivatorUtilities.CreateInstance<Scraper>(Host.Services, new NetworkClock(time));
        var places = await TakeEveryPlaceAsync();
        var request = RequestOf(NewSite(), Price);
        var scrape = impatient.ScrapeAsync(request, Member, Ct);
        await WaitForCallerAsync();

        // Act
        time.Advance(TimeSpan.FromMilliseconds(request.Request.TimeoutMs * 0.97));
        var failed = await Record.ExceptionAsync(() => scrape);
        places.ForEach(place => place.Dispose());

        // Assert
        failed.Assert.Refused(ErrorCode.Timeout);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Stop_While_A_Page_Of_A_Job_Waits_It_Is_Kept_When_Its_Actions_Ran(bool hasActed)
    {
        // Arrange
        var steps = new RecordedSteps();
        var progress = new ActionProgress();
        if (hasActed) progress.Begin("action 1", 0, 1);
        var time = new FakeTimeProvider();
        var patient = ActivatorUtilities.CreateInstance<Scraper>(Host.Services, new NetworkClock(time));
        var places = await TakeEveryPlaceAsync();
        var request = RequestOf(NewSite(), new MarkdownFormat(), Price);
        var scrape = patient.ScrapeAsync(request, Job, progress, steps, Ct);
        await steps.Left.WaitAsync(Ct);
        time.Advance(TimeSpan.FromHours(1));

        // Act
        await steps.StopAsync();
        ScrapeResult? result = null;
        var ended = await Record.ExceptionAsync(async () => result = await scrape);
        places.ForEach(place => place.Dispose());

        // Assert
        (ended is OperationCanceledException).Should().Be(!hasActed);
        (result?.Markdown is not null).Should().Be(hasActed);
        (result?.Warnings.Any(warning => warning.Contains("Crawlstone stopped")) is true).Should().Be(hasActed);
        steps.HasBegun.Should().BeFalse();
        Places.HeldByJobs.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Full_Line_At_The_Model_A_Page_With_More_Than_Json_Is_There_With_A_Warning()
    {
        // Arrange
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var places = await TakeEveryPlaceAsync();
        var waiting = FillTheLine(places.Count, leaving.Token);

        // Act
        var result = await ScrapeAsync(NewSite(), new MarkdownFormat(), Price);
        await leaving.CancelAsync();
        await Record.ExceptionAsync(() => Task.WhenAll(waiting));
        places.ForEach(place => place.Dispose());

        // Assert
        result.Markdown.Should().Contain(Scraping.Text);
        result.Warnings.Should().ContainSingle(warning => warning.Contains("Too many pages are waiting"));
    }

    [Fact]
    public async Task Given_A_Line_That_Filled_While_A_Scrape_Waited_For_Its_Slot_Nothing_Is_Fetched()
    {
        // Arrange
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var site = NewSite();
        var slots = await TakeEverySlotAsync();
        var scrape = ScrapeAsync(site, Price);
        var places = await TakeEveryPlaceAsync();
        var waiting = FillTheLine(places.Count, leaving.Token);

        // Act
        slots.ForEach(slot => slot.Dispose());
        var refused = await Record.ExceptionAsync(() => scrape);
        await leaving.CancelAsync();
        await Record.ExceptionAsync(() => Task.WhenAll(waiting));
        places.ForEach(place => place.Dispose());

        // Assert
        site.Requests.Should().BeEmpty();
        refused.Assert.Refused(ErrorCode.RateLimited);
    }

    [Fact]
    public async Task Given_Too_Many_Callers_Waiting_For_The_Model_The_Next_Is_Refused_Before_The_Fetch()
    {
        // Arrange
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var site = NewSite();
        var places = await TakeEveryPlaceAsync();
        var waiting = FillTheLine(places.Count, leaving.Token);

        // Act
        var refused = await Record.ExceptionAsync(() => ScrapeAsync(site, Price));
        var plain = await ScrapeAsync(site, new MarkdownFormat());
        await leaving.CancelAsync();
        await Record.ExceptionAsync(() => Task.WhenAll(waiting));
        places.ForEach(place => place.Dispose());

        // Assert
        site.Requests.Where(request => request.Path == "/").Should().ContainSingle();
        plain.Markdown.Should().NotBeNull();
        refused.Assert.Refused(ErrorCode.RateLimited);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Caller_That_Leaves_Its_Page_Holds_No_Place(bool isAtModel)
    {
        // Arrange
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var places = isAtModel ? [] : await TakeEveryPlaceAsync();
        Model.AlwaysSays(PriceAnswer, new TaskCompletionSource().Task);
        var scrape = Scraper.ScrapeAsync(RequestOf(NewSite(), Price), Member, leaving.Token);
        if (isAtModel) await Model.WaitForCallsAsync(1, Ct);
        else await WaitForCallerAsync();

        // Act
        await leaving.CancelAsync();
        var left = await Record.ExceptionAsync(() => scrape);
        places.ForEach(place => place.Dispose());

        // Assert
        Places.Held.Should().Be(0);
        Places.CallersWaiting.Should().Be(0);
        left.Should().BeAssignableTo<OperationCanceledException>();
    }

    [Fact]
    public async Task Given_A_Page_Of_A_Job_The_Wait_For_The_Model_Takes_None_Of_Its_Time()
    {
        // Arrange
        var time = new FakeTimeProvider();
        var steps = new RecordedSteps();
        var patient = ActivatorUtilities.CreateInstance<Scraper>(Host.Services, new NetworkClock(time));
        var places = new List<IDisposable>();
        while (Places.Held < Options.PagesOfJobs()) places.Add(await Places.EnterForJobAsync(owner: null, Ct));
        Model.Says(PriceAnswer);

        // Act
        var scrape = patient.ScrapeAsync(RequestOf(NewSite(), Price), Job, new ActionProgress(), steps, Ct);
        await steps.Left.WaitAsync(Ct);
        time.Advance(TimeSpan.FromHours(1));
        var hasBegun = steps.HasBegun;
        places.ForEach(place => place.Dispose());
        var result = await scrape;

        // Assert
        hasBegun.Should().BeFalse();
        steps.HasBegun.Should().BeTrue();
        result.Json.Should().NotBeNull();
        result.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Neither_The_Key_Nor_A_Page_Nor_An_Answer_Is_Logged()
    {
        // Arrange
        Model
            .Fails(ProviderFailure.Of(500))
            .Says($"""no json: {Extraction.Summary}""")
            .Says($"""no json: {Extraction.Summary}""");

        // Act
        await Record.ExceptionAsync(() => ScrapeAsync(NewSite(), Price));

        // Assert
        var logged = ((ModelFixture)Fixture).Logs.Text;
        logged.Should().Contain("failed with status 500");
        logged.Should().NotContain(ModelFixture.Key);
        logged.Should().NotContain(Scraping.Text);
        logged.Should().NotContain(Extraction.Summary);
    }

    private async Task<List<IDisposable>> TakeEveryPlaceAsync()
    {
        var taken = new List<IDisposable>();

        while (taken.Count < Options.ConcurrentPages)
        {
            taken.Add(await Places.EnterAsync(owner: null, Ct));
        }

        return taken;
    }

    private List<Task<IDisposable>> FillTheLine(int places, CancellationToken cancellationToken) =>
    [
        .. Enumerable
            .Range(0, 2 * places)
            .Select(_ => Places.EnterAsync(owner: null, cancellationToken))
    ];

    private async Task<List<IDisposable>> TakeEverySlotAsync()
    {
        var slots = Host.Services.GetRequiredService<ScrapeSlots>();
        var limits = Host.Services.GetRequiredService<IOptionsMonitor<LimitsOptions>>();
        var taken = new List<IDisposable>();

        while (taken.Count < limits.CurrentValue.ConcurrentScrapes)
        {
            taken.Add(await slots.EnterAsync(Ct).WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct));
        }

        return taken;
    }

    private async Task WaitForCallerAsync()
    {
        while (Places.CallersWaiting == 0)
        {
            Ct.ThrowIfCancellationRequested();
            await Task.Yield();
        }
    }

    private SiteHost NewSite() => Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(Scraping.Page));

    private static ScrapeRequest RequestOf(SiteHost site, params FormatRequest[] formats) =>
        new()
        {
            Url = site.Url("/"),
            Formats = formats
        };

    private Task<ScrapeResult> ScrapeAsync(SiteHost site, params FormatRequest[] formats) =>
        Scraper.ScrapeAsync(RequestOf(site, formats), Member, Ct);
}
