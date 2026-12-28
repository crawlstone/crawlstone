using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Tests.Common.Errors.Support;
using Crawlstone.Tests.Components.ApiKeys.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Common.Errors;

// A key where the dashboard asks for a member, told in the facade's words
[Collection(nameof(AppTestCollection))]
public class CompatErrorTests(AppFixture fixture) : TestBase(fixture)
{
    private ApiKeyTestData Key => Data.Of<ApiKeyTestData>();

    [Fact]
    public async Task Given_A_Key_Where_A_Member_Is_Needed_The_Answer_Is_403()
    {
        // Arrange
        var key = await IssueAsync(requestsPerMinute: null);

        // Act
        var result = await GetAsync(CompatFailureEndpoints.ForMembers, 403, key);

        // Assert
        result.Assert.CompatError("FORBIDDEN");
    }

    private Task<IScenarioResult> GetAsync(string url, int status, IssuedApiKey? key = null) =>
        Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            if (key is not null) scenario.WithBearer(key.Secret);
            scenario.StatusCodeShouldBe(status);
        });

    private Task<IssuedApiKey> IssueAsync(int? requestsPerMinute)
    {
        var member = new Caller(CallerKind.User, null, Key.Member);

        return Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Key.Name, requestsPerMinute), member, Ct);
    }
}
