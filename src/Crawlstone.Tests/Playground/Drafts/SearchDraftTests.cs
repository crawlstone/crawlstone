using Crawlstone.Dashboard.Playground.Drafts;

namespace Crawlstone.Tests.Playground.Drafts;

public class SearchDraftTests : UnitTestBase
{
    private static readonly SearchDraftValidator Validator = new();

    [Fact]
    public void Given_Empty_And_Wrong_Fields_Each_Is_Named()
    {
        // Arrange
        var draft = new SearchDraft
        {
            Limit = "ten",
            Range = SearchDraft.CustomRange,
            From = "2026-02-01",
            To = "2026-01-01",
            TimeoutMs = "-1"
        };

        draft.Sources.Clear();

        // Act
        var validation = Validator.Validate(draft);

        // Assert
        validation.ToDictionary().Keys.Should().BeEquivalentTo(
            "query", "sources", "limit", "timeRange", "timeoutMs");
    }
}
