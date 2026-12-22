using System.Text.Json.Nodes;
using Flint.Features.ApiKeys;
using Flint.Features.Searching;
using Flint.Infrastructure.Callers;
using Flint.Tests.Features.ApiKeys.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Searching.Support;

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
