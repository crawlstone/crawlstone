using System.Text.Json.Nodes;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Tests.Activity.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Firecrawl.Endpoints;

public class UsageHistoryEndpointTests(ActivityFixture fixture) : ActivityTestBase(fixture)
{
    private static readonly DateTimeOffset October = new(2026, 10, 31, 23, 59, 59, TimeSpan.Zero);
    private static readonly DateTimeOffset November = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Given_Requests_Of_Two_Months_Each_Month_Counts_What_Succeeded_Of_The_Key()
    {
        // Arrange
        var key = await IssueKeyAsync();
        await StoreAsync(
            RecordOf(key.Id, October, RequestKind.Scrape),
            RecordOf(key.Id, November, RequestKind.Search),
            RecordOf(key.Id, November, RequestKind.JobPage),
            RecordOf(key.Id, November, RequestKind.Crawl),
            RecordOf(key.Id, November, RequestKind.Scrape) with { Outcome = RequestOutcome.Failed },
            RecordOf(NewId(), November, RequestKind.Scrape));

        // Act
        var result = await GetAsync(key, GetCreditHistoryEndpoint.Route);

        // Assert
        var expected =
            """
            {
              "success": true,
              "periods": [
                {
                  "startDate": "2026-10-01T00:00:00+00:00", "endDate": "2026-10-31T23:59:59+00:00",
                  "totalCredits": 1, "creditsUsed": 1
                },
                {
                  "startDate": "2026-11-01T00:00:00+00:00", "endDate": "2026-11-30T23:59:59+00:00",
                  "totalCredits": 2, "creditsUsed": 2
                }
              ]
            }
            """;
        JsonNode.DeepEquals(JsonNode.Parse(result.ReadAsText()), JsonNode.Parse(expected))
            .Should().BeTrue(result.ReadAsText());
    }

    [Fact]
    public async Task Given_Calls_Of_A_Model_Their_Tokens_Are_Counted_Under_The_Name_Of_The_Key()
    {
        // Arrange
        var key = await IssueKeyAsync();
        await StoreAsync(
            RecordOf(key.Id, November, RequestKind.Scrape) with { Tokens = new ModelUsage(100, 20) },
            RecordOf(key.Id, November, RequestKind.Scrape) with { Tokens = new ModelUsage(3, 0) });

        // Act
        var result = await GetAsync(key, $"{GetTokenHistoryEndpoint.Route}?byApiKey=true");

        // Assert
        var period = JsonNode.Parse(result.ReadAsText())!["periods"]![0]!;
        period["tokensUsed"]!.GetValue<int>().Should().Be(123);
        period["totalTokens"]!.GetValue<int>().Should().Be(123);
        period["apiKey"]!.GetValue<string>().Should().Be(Requests.KeyName);
    }

    private Guid NewId() => Host.Services.GetRequiredService<Ids>().New();

    private RequestRecord RecordOf(Guid keyId, DateTimeOffset at, RequestKind kind) =>
        RequestRecords.WithId(NewId()) with
        {
            KeyId = keyId,
            Kind = kind,
            At = at
        };

    private async Task StoreAsync(params RequestRecord[] records)
    {
        await using var session = Host.Services.GetRequiredService<IDocumentStore>().LightweightSession();
        session.Store(records);
        await session.SaveChangesAsync(Ct);
    }
}
