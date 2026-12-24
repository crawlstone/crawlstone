using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Features.Activity.Support;

[Collection(nameof(ActivityTestCollection))]
public abstract class ActivityTestBase(ActivityFixture fixture) : TestBase(fixture)
{
    protected ActivityTestData Requests => Data.Of<ActivityTestData>();

    protected static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    protected static Caller Job => new(CallerKind.Job, null, "Crawl");

    protected RequestLog Log => Host.Services.GetRequiredService<RequestLog>();

    protected Task<IssuedApiKey> IssueKeyAsync() =>
        Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Requests.KeyName), Member, Ct);

    protected Task<IScenarioResult> GetAsync(IssuedApiKey key, string url) =>
        Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.WithBearer(key.Secret);
            scenario.IgnoreStatusCode();
        });

    protected Task<RequestRecord> RecordOfAsync(IScenarioResult result) =>
        Host.WaitForRecordAsync(result.RequestId, Ct);
}
