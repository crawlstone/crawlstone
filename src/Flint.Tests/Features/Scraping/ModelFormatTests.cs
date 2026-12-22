using System.Text.Json;
using System.Text.Json.Nodes;
using Flint.Features.ApiKeys;
using Flint.Features.Fetching;
using Flint.Features.Scraping;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Activity.Support;
using Flint.Tests.Features.ApiKeys.Support;
using Flint.Tests.Features.Extraction.Support;
using Flint.Tests.Features.Scraping.Support;
using Flint.Tests.Testing.Assertions;
using Flint.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Scraping;

public class ModelFormatTests(ModelFixture fixture) : TestBase(fixture), IClassFixture<ModelFixture>
{
    private const string PriceAnswer = """{"price":12}""";

    private static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    private static JsonFormat Price => new()
    {
        Schema = ExtractorBench.Schema("""{"properties":{"price":{"type":"integer"}},"required":["price"]}""")
    };

    private ScrapingTestData Scraping => Data.Of<ScrapingTestData>();

    private ExtractionTestData Extraction => Data.Of<ExtractionTestData>();

    private ScriptedChatClient Model => ((ModelFixture)Fixture).ModelFor(Scraping.Text);

    private IScraper Scraper => Host.Services.GetRequiredService<IScraper>();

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
        var crawl = new Caller(CallerKind.Job, null, "Crawl");
        Model.Fails(ProviderFailure.Of(401));

        // Act
        var result = await Scraper.ScrapeAsync(RequestOf(site, Price), crawl, Ct);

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
