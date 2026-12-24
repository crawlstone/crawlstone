using Crawlstone.Engine.Tests.Features.Proxies.Support;
using Crawlstone.Engine.Tests.Features.Searching.Support;
using Crawlstone.Engine.Tests.Security.Secrets.Support;

namespace Crawlstone.Engine.Tests.Features.Searching;

public class SearchSecrecyTests(SearchingFixture fixture) : SearchingTestBase(fixture)
{
    [Fact]
    public void Given_A_Planted_Secret_The_Looks_At_The_Log_And_The_Spans_Find_It()
    {
        // Arrange
        using var spans = new SpanRecorder();

        // Act
        var traced = Planted.PlantInSpan(Searching.Key);
        var logged = Host.Services.PlantInLog(Searching.Key);

        // Assert
        Fixture.Logs.Text.Should().ContainAll(logged);
        spans.Text.Should().ContainAll(traced);
    }

    [Fact]
    public async Task No_Log_Line_And_No_Span_Holds_The_Query_Or_A_Key()
    {
        // Arrange
        using var spans = new SpanRecorder();
        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.SearXngWithout("duckduckgo"));
        Fixture.BraveAnswers(Searching.Query, ProviderAnswers.BraveWeb("https://a.test/"));
        var word = Searching.Query.Split(' ')[1];

        // Act
        await PostAsync(new { query = Searching.Query }, 200);

        // Assert
        spans.Text.Should().Contain("System.Net.Http");
        spans.Text.Should().NotContainAny(word, SearchingFixture.Key, "/brave/web/search");
        Fixture.Logs.Text.Should().Contain("Search provider SearXng failed");
        Fixture.Logs.Text.Should().NotContainAny(word, SearchingFixture.Key);
    }
}
