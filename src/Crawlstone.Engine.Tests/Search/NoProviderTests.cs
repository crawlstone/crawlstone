using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Search.Endpoints;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Search.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Search;

public class NoProviderTests(NoProviderFixture fixture) : TestBase(fixture), IClassFixture<NoProviderFixture>
{
    private SearchingTestData Searching => Data.Of<SearchingTestData>();

    [Fact]
    public async Task Given_No_Provider_Search_Is_Unavailable_And_Names_The_Settings()
    {
        // Arrange
        var key = await Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Searching.Title), new(CallerKind.User, null, "Anna Gruber"), Ct);

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Json(new { query = Searching.Query }).ToUrl(PostSearchEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(503);
        });

        // Assert
        result.ReadAsText().Should().Contain("No search provider is set up.");
    }
}
