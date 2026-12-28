using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Map;
using Crawlstone.Engine.Map.Endpoints;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Map.Results;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Map.Support;

[Collection(nameof(MappingTestCollection))]
public abstract class MappingTestBase(MappingFixture fixture) : TestBase(fixture)
{
    protected static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    protected MappingTestData Mapping => Data.Of<MappingTestData>();

    protected static MapRequest RequestOf(SiteHost host) =>
        new()
        {
            Url = host.Url("/")
        };

    protected Task<MapResult> MapAsync(MapRequest request) =>
        Host.Services
            .GetRequiredService<ISiteMapper>()
            .MapAsync(request, Member, Ct);

    // Of one site, whose host and port are the same everywhere
    protected static IEnumerable<string> PathsOf(MapResult result) =>
        result.Links.Select(link => link.Url.PathAndQuery);

    protected static JsonNode Body(IScenarioResult result) => JsonNode.Parse(result.ReadAsText())!;

    protected Task<IssuedApiKey> IssueKeyAsync() =>
        Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Mapping.Title), Member, Ct);

    protected async Task<IScenarioResult> PostAsync(string request, int status)
    {
        var key = await IssueKeyAsync();

        return await Host.Scenario(scenario =>
        {
            scenario.Post.Text(request).ToUrl(PostMapEndpoint.Route);
            scenario.WithBearer(key.Secret);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(status);
        });
    }
}
