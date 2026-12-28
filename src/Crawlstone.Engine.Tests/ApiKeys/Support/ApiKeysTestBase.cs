using System.Text.Json;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.ApiKeys.Secrets;
using Crawlstone.Engine.ApiKeys.Usage;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.ApiKeys.Support;

[Collection(nameof(ApiKeysTestCollection))]
public abstract class ApiKeysTestBase(ApiKeysFixture fixture) : TestBase(fixture)
{
    protected ApiKeyTestData Key => Data.Of<ApiKeyTestData>();

    protected Caller Member => new(CallerKind.User, null, Key.Member);

    protected IAlbaHost Other => fixture.Other;

    protected FullLog Logs => fixture.Logs;

    protected DateTimeOffset Now => Fixture.Clock.GetUtcNow();

    protected ApiKeyAdministration Keys => Host.Services.GetRequiredService<ApiKeyAdministration>();

    protected ApiKeyAdministration OtherKeys => Other.Services.GetRequiredService<ApiKeyAdministration>();

    protected Task<IAlbaHost> StartInstanceAsync() => fixture.StartInstanceAsync();

    protected IssueApiKey IssueApiKey() => new(Key.Name);

    protected Task<IssuedApiKey> IssueAsync() => IssueAsync(IssueApiKey());

    protected Task<IssuedApiKey> IssueAsync(IssueApiKey request) => Keys.IssueAsync(request, Member, Ct);

    protected static async Task<int> StatusOfAsync(IAlbaHost host, ApiKeySecret secret, string url = CallerEndpoints.Api)
    {
        var result = await host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.WithBearer(secret);
            scenario.IgnoreStatusCode();
        });

        return result.Context.Response.StatusCode;
    }

    protected Task<int> StatusOfAsync(ApiKeySecret secret) => StatusOfAsync(Host, secret);

    protected static async Task<JsonElement> JsonOfAsync(IScenarioResult result)
    {
        var text = await result.ReadAsTextAsync();
        return JsonDocument.Parse(text).RootElement;
    }

    // The clock moves in every round, since the writer may not have started its wait at the first one
    protected async Task WaitForWriteAsync(Guid keyId)
    {
        using var patience = new CancellationTokenSource(Timeouts.Projection, TimeProvider.System);

        while (await LoadAsync<ApiKeyUsage>(keyId) is null)
        {
            patience.Token.ThrowIfCancellationRequested();
            Fixture.Clock.Advance(ApiKeyUsageWriter.Interval);
        }
    }
}
