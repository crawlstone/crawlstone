using Crawlstone.Components.Words;
using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.Extraction;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Webhooks;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Tests.Components.Words;

public class EnumLabelsTests : UnitTestBase
{
    [Fact]
    public void Given_Every_Rung_Each_Has_Words_Of_Its_Own()
    {
        // Act
        var labels = Enum.GetValues<FetchRung>().Select(rung => rung.Label);

        // Assert
        labels.Should().Equal(
            "Fetched directly", "Rendered in browser", "Direct through proxy", "Browser through proxy");
    }

    [Fact]
    public void Given_Every_Search_Provider_Each_Reads_As_It_Is_Written()
    {
        // Act
        var labels = Enum.GetValues<SearchProviderKind>().Select(provider => provider.Label);

        // Assert
        labels.Should().Equal("SearXNG", "Brave", "Serper");
    }

    [Fact]
    public void Given_Every_Shown_Status_And_Code_None_Prints_A_Placeholder_Or_Repeats()
    {
        // Act
        string[][] sets =
        [
            [.. Enum.GetValues<JobStatus>().Select(value => value.Label)],
            [.. Enum.GetValues<JobKind>().Select(value => value.Label)],
            [.. Enum.GetValues<RequestKind>().Select(value => value.Label)],
            [.. Enum.GetValues<RequestOutcome>().Select(value => value.Label)],
            [.. Enum.GetValues<CallerKind>().Select(value => value.Label)],
            [.. Enum.GetValues<ErrorCode>().Select(value => value.Label)],
            [.. Enum.GetValues<JobPageState>().Select(value => value.Label)],
            [.. Enum.GetValues<WebhookEvent>().Select(value => value.Label)],
            [.. Enum.GetValues<WebhookDeliveryState>().Select(value => value.Label)],
            [.. Enum.GetValues<StructuredOutput>().Select(value => value.Label)]
        ];

        // Assert
        sets.Should().OnlyContain(set => !set.Contains("Unknown") && set.Distinct().Count() == set.Length);
    }
}
