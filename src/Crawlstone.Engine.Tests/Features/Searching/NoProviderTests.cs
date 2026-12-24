using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Features.Searching.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Features.Searching;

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
