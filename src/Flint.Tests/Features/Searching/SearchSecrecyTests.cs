using System.Collections.Concurrent;
using System.Diagnostics;
using Flint.Tests.Features.Searching.Support;

namespace Flint.Tests.Features.Searching;

public class SearchSecrecyTests(SearchingFixture fixture) : SearchingTestBase(fixture)
{
    [Fact]
    public async Task No_Log_Line_And_No_Span_Holds_The_Query_Or_A_Key()
    {
        // Arrange
        var spans = new ConcurrentQueue<System.Diagnostics.Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = spans.Enqueue
        };

        Fixture.SearXngAnswers(Searching.Query, ProviderAnswers.SearXngWithout("duckduckgo"));
        Fixture.BraveAnswers(Searching.Query, ProviderAnswers.BraveWeb("https://a.test/"));
        ActivitySource.AddActivityListener(listener);
        var word = Searching.Query.Split(' ')[1];

        // Act
        await PostAsync(new { query = Searching.Query }, 200);

        // Assert
        var texts = spans.SelectMany(span => span.TagObjects.Select(tag => $"{span.DisplayName} {tag.Value}"));
        var traced = string.Join('\n', texts);
        spans.Select(span => span.Source.Name).Should().Contain("System.Net.Http");
        traced.Should().NotContainAny(word, SearchingFixture.Key, "/brave/web/search");
        Fixture.Logs.Text.Should().Contain("Search provider SearXng failed");
        Fixture.Logs.Text.Should().NotContainAny(word, SearchingFixture.Key);
    }
}
