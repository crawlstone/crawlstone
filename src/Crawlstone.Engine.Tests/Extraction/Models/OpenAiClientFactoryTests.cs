using System.Text.Json;
using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Extraction.Support;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Extraction.Models;

public class OpenAiClientFactoryTests : UnitTestBase
{
    private ExtractionTestData Extraction => Data.Of<ExtractionTestData>();

    private PageText Page => new(new Uri("https://shop.test/"), Extraction.Title, Extraction.Markdown);

    [Fact]
    public async Task The_Request_Has_The_Key_The_Model_And_The_Schema_As_It_Was_Written()
    {
        // Arrange
        const string schema =
            """{"properties":{"price":{"type":"integer","minimum":1},"old":{"items":[{"type":"string"}]}},"required":["price"]}""";
        JsonElement sent = default;
        await using var site = await ModelSite.StartAsync(Extraction);
        site.Provider.Answer(ModelSite.ChatPath, async context =>
        {
            sent = await JsonSerializer.DeserializeAsync<JsonElement>(context.Request.Body, cancellationToken: Ct);
            await ModelSite.Answer("""{"price":1}""")(context);
        });

        // Act
        var query = new JsonQuery(ExtractorBench.Schema(schema), Extraction.Prompt);
        var extraction = await site.Extractor.ExtractAsync(Page, query, Timeouts.Fetch, Ct);

        // Assert
        site.Provider.Requests.Should().ContainSingle();
        site.Provider.Requests[0].Header("Authorization").Should().Be($"Bearer {Extraction.Key}");
        sent.GetProperty("model").GetString().Should().Be(Extraction.Model);
        var format = sent.GetProperty("response_format").GetProperty("json_schema");
        JsonElement.DeepEquals(format.GetProperty("schema"), query.Schema!.Value).Should().BeTrue();
        extraction.Usage.Should().Be(new ModelUsage(12, 3));
    }

    [Fact]
    public async Task Given_A_Provider_As_Strict_As_Claude_Json_And_Summary_Are_Read()
    {
        // Arrange
        const string schema = """{"type":"object","properties":{"price":{"type":"integer"}},"required":["price"]}""";
        await using var site = await ModelSite.StartAsync(Extraction);
        site.Provider.Answer(ModelSite.ChatPath, ModelSite.StrictAnswer("""{"price":1}"""));

        // Act
        var query = new JsonQuery(ExtractorBench.Schema(schema), Extraction.Prompt);
        var extraction = await site.Extractor.ExtractAsync(Page, query, Timeouts.Fetch, Ct);
        var summary = await site.Extractor.SummarizeAsync(Page, Timeouts.Fetch, Ct);

        // Assert
        extraction.Value.GetProperty("price").GetInt32().Should().Be(1);
        summary.Text.Should().NotBeEmpty();
        site.Provider.Requests.Should().HaveCount(7);
    }

    [Fact]
    public async Task Given_A_Planted_Key_The_Look_At_The_Log_Finds_It()
    {
        // Arrange
        await using var site = await ModelSite.StartAsync(Extraction);

        // Act
        var planted = site.Services.PlantInLog(Extraction.Key);

        // Assert
        site.Logs.Text.Should().ContainAll(planted);
    }

    [Fact]
    public async Task Given_A_Refused_Key_It_Stands_In_No_Log_And_No_Failure()
    {
        // Arrange
        var error = new { error = new { message = $"Incorrect API key: {Extraction.Key}", code = "invalid_api_key" } };
        await using var site = await ModelSite.StartAsync(Extraction);
        site.Provider.Answer(ModelSite.ChatPath, ModelSite.Json(error, StatusCodes.Status401Unauthorized));

        // Act
        var act = () => site.Extractor.SummarizeAsync(Page, Timeouts.Fetch, Ct);
        var exception = await Record.ExceptionAsync(act);

        // Assert
        exception!.ToString().Should().Contain("refused the key");
        exception.ToString().Should().NotContain(Extraction.Key);
        site.Logs.Text.Should().Contain("401");
        site.Logs.Text.Should().NotContain(Extraction.Key);
        site.Logs.Text.Should().NotContain(Extraction.Markdown);
    }

    [Fact]
    public async Task Given_A_Busy_Provider_Its_Pause_Is_Kept_And_The_Library_Repeats_Nothing_Itself()
    {
        // Arrange
        await using var site = await ModelSite.StartAsync(Extraction);
        site.Provider.Answer(ModelSite.ChatPath, SiteAnswers.InTurn(
            SiteAnswers.Status(503), SiteAnswers.Status(503), ModelSite.Answer(Extraction.Summary)));

        // Act
        var summary = await site.Extractor.SummarizeAsync(Page, Timeouts.Fetch, Ct);

        // Assert
        summary.Text.Should().Be(Extraction.Summary);
        site.Provider.Requests.Should().HaveCount(3);
    }

    [Fact]
    public async Task Given_A_Redirect_The_Key_Does_Not_Follow_It()
    {
        // Arrange
        await using var site = await ModelSite.StartAsync(Extraction);
        site.Provider.Answer(ModelSite.ChatPath, SiteAnswers.Redirect("/elsewhere"));

        // Act
        var act = () => site.Extractor.SummarizeAsync(Page, Timeouts.Fetch, Ct);

        // Assert
        await act.Assert.FailsWithAsync(ErrorCode.LlmUnavailable);
        site.Provider.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_An_Answer_Without_An_End_It_Is_Not_Read_Any_Further()
    {
        // Arrange
        var left = new TaskCompletionSource();
        await using var site = await ModelSite.StartAsync(Extraction);
        site.Provider.Answer(ModelSite.ChatPath, SiteAnswers.Endless(left));

        // Act
        var act = () => site.Extractor.SummarizeAsync(Page, Timeouts.Fetch, Ct);

        // Assert
        await act.Assert.FailsWithAsync(ErrorCode.LlmUnavailable);
        site.Provider.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_An_Answer_That_Is_No_Json_It_Can_Not_Be_Read()
    {
        // Arrange
        await using var site = await ModelSite.StartAsync(Extraction);
        site.Provider.Answer(ModelSite.ChatPath, SiteAnswers.Html("<p>Sign in"));

        // Act
        var act = () => site.Extractor.SummarizeAsync(Page, Timeouts.Fetch, Ct);

        // Assert
        var error = await act.Assert.FailsWithAsync(ErrorCode.LlmUnavailable);
        error.Message.Should().Contain("can't read");
    }

    [Fact]
    public async Task Given_No_Provider_At_The_Address_It_Is_Unreachable()
    {
        // Arrange
        await using var site = await ModelSite.StartAsync(Extraction);
        site.Provider.Answer(ModelSite.ChatPath, SiteAnswers.Reset());

        // Act
        var act = () => site.Extractor.SummarizeAsync(Page, Timeouts.Fetch, Ct);

        // Assert
        var error = await act.Assert.FailsWithAsync(ErrorCode.LlmUnavailable);
        error.Message.Should().Contain("could not be reached");
    }
}
