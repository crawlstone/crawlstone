using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Search.Endpoints;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Search.Support;

[Collection(nameof(SearchingTestCollection))]
public abstract class SearchingTestBase(SearchingFixture fixture) : TestBase(fixture)
{
    public new SearchingFixture Fixture { get; } = fixture;

    protected SearchingTestData Searching => Data.Of<SearchingTestData>();

    protected static JsonNode Body(IScenarioResult result) => JsonNode.Parse(result.ReadAsText())!;

    protected Task<IssuedApiKey> IssueKeyAsync() =>
        Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Searching.Title), new(CallerKind.User, null, "Anna Gruber"), Ct);

    protected async Task<IScenarioResult> PostAsync(object request, int status)
    {
        var key = await IssueKeyAsync();

        return await Host.Scenario(scenario =>
        {
            scenario.Post.Json(request).ToUrl(PostSearchEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });
    }
}
