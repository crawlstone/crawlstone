using Crawlstone.Engine.Features.Extraction;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Tests.Features.Extraction.Support;

namespace Crawlstone.Engine.Tests.Features.Extraction;

public class ModelTrialTests : UnitTestBase
{
    private ExtractionTestData Extraction => Data.Of<ExtractionTestData>();

    [Fact]
    public async Task Given_A_Model_That_Answers_It_Works_And_Is_Named()
    {
        // Arrange
        await using var site = await ModelSite.StartAsync(Extraction);
        site.Provider.Answer(ModelSite.ChatPath, ModelSite.Answer("""{"color":"green"}"""));

        // Act
        var result = await site.Trial.RunAsync(Ct);

        // Assert
        result.Works.Should().BeTrue(result.Message);
        result.Message.Should().StartWith($"{Extraction.Model} answered in ");
        site.Provider.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Refused_Key_It_Says_So_Without_The_Key()
    {
        // Arrange
        await using var site = await ModelSite.StartAsync(Extraction);
        var refusal = new
        {
            error = new { message = $"Incorrect API key provided: {Extraction.Key}" }
        };
        site.Provider.Answer(ModelSite.ChatPath, ModelSite.Json(refusal, 401));

        // Act
        var result = await site.Trial.RunAsync(Ct);

        // Assert
        result.Should().Be(new SettingsTestResult(false, "The model provider refused the key."));
    }

    [Fact]
    public async Task Given_A_Model_That_Writes_No_Json_It_Does_Not_Work()
    {
        // Arrange
        await using var site = await ModelSite.StartAsync(Extraction);
        site.Provider.Answer(ModelSite.ChatPath, ModelSite.Answer("green"));

        // Act
        var result = await site.Trial.RunAsync(Ct);

        // Assert
        result.Works.Should().BeFalse();
        result.Message.Should().Contain("not in the form it was asked for");
    }

    [Fact]
    public async Task Given_An_Answer_That_Was_Cut_Off_It_Names_The_Settings_That_Did_It()
    {
        // Arrange
        await using var site = await ModelSite.StartAsync(Extraction);
        var cut = new
        {
            id = "chat-1",
            created = 1,
            model = "any",
            @object = "chat.completion",
            choices = new[] { new { index = 0, finish_reason = "length", message = new { role = "assistant", content = "{" } } }
        };
        site.Provider.Answer(ModelSite.ChatPath, ModelSite.Json(cut));

        // Act
        var result = await site.Trial.RunAsync(Ct);

        // Assert
        result.Message.Should().Contain("longer than the settings allow");
    }
}
