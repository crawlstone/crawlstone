using Crawlstone.Components.Shell.Navigation;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Tests.Features.ApiKeys.Support;
using Crawlstone.Tests.Infrastructure.Authentication.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Infrastructure.Authentication;

// A session opens the dashboard alone and a key the API alone, whether or not a route says so itself
[Collection(nameof(ProductionTestCollection))]
public class SchemeSeparationTests(ProductionFixture fixture) : TestBase(fixture)
{
    private ApiKeyTestData Key => Data.Of<ApiKeyTestData>();

    [Theory]
    [InlineData(GetMeEndpoint.Route)]
    [InlineData(CallerEndpoints.ApiWithoutPolicy)]
    [InlineData(CallerEndpoints.CompatWithoutPolicy)]
    [InlineData("/api/v1/no-such-route")]
    [InlineData("/v2/no-such-route")]
    [InlineData("/API/v1/me")]
    public async Task Given_A_Members_Session_The_Api_Answers_401(string url)
    {
        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.SignedInWith(Fixture, ProductionFixture.RequiredGroup);
            scenario.StatusCodeShouldBe(401);
        });
    }

    [Fact]
    public async Task Given_A_Members_Session_A_Post_To_The_Api_Answers_401()
    {
        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Post.Url(CallerEndpoints.ApiWithoutPolicy);
            scenario.SignedInWith(Fixture, ProductionFixture.RequiredGroup);
            scenario.StatusCodeShouldBe(401);
        });
    }

    [Theory]
    [InlineData(CallerEndpoints.Api)]
    [InlineData(CallerEndpoints.ApiWithoutPolicy)]
    [InlineData(CallerEndpoints.CompatWithoutPolicy)]
    public async Task Given_A_Key_The_Api_Knows_Its_Caller(string url)
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.WithBearer(issued.Secret);
        });

        // Assert
        var caller = await result.ReadAsTextAsync();
        caller.Should().Contain("\"kind\":\"apiKey\"");
        caller.Should().Contain($"\"keyId\":\"{issued.Id}\"");
        caller.Should().Contain($"\"name\":\"{issued.Name}\"");
    }

    [Fact]
    public async Task Given_A_Key_And_A_Members_Session_The_Key_Is_The_Caller()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(CallerEndpoints.ApiWithoutPolicy);
            scenario.WithBearer(issued.Secret);
            scenario.SignedInWith(Fixture, ProductionFixture.RequiredGroup);
        });

        // Assert
        var caller = await result.ReadAsTextAsync();
        caller.Should().Contain(issued.Name);
    }

    [Fact]
    public async Task Given_A_Key_An_Unknown_Api_Route_Is_Not_Found()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url("/api/v1/no-such-route");
            scenario.WithBearer(issued.Secret);
            scenario.StatusCodeShouldBe(404);
        });
    }

    [Theory]
    [InlineData(NavEntries.Home)]
    [InlineData("/api-keys")]
    [InlineData(CallerEndpoints.WithoutPolicy)]
    public async Task Given_A_Key_The_Dashboard_Answers_401(string url)
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.WithBearer(issued.Secret);
            scenario.StatusCodeShouldBe(401);
        });

        // Assert
        result.Context.Response.Headers.Location.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Key_An_Api_Route_For_Members_Answers_403()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url(CallerEndpoints.ApiForMembers);
            scenario.WithBearer(issued.Secret);
            scenario.StatusCodeShouldBe(403);
        });
    }

    [Fact]
    public async Task Given_A_Members_Session_A_Route_Without_A_Policy_Knows_Its_Caller()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(CallerEndpoints.WithoutPolicy);
            scenario.SignedInWith(Fixture, ProductionFixture.RequiredGroup);
        });

        // Assert
        var caller = await result.ReadAsTextAsync();
        caller.Should().Contain("\"kind\":\"user\"");
        caller.Should().Contain("\"name\":\"Test user\"");
    }

    [Fact]
    public async Task Given_A_Session_Without_The_Group_A_Route_Without_A_Policy_Is_Refused()
    {
        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url(CallerEndpoints.WithoutPolicy);
            scenario.SignedInWith(Fixture, "staff");
            scenario.StatusCodeShouldBe(302);
        });
    }

    [Fact]
    public async Task Given_A_Session_Without_The_Group_A_Refused_Request_Names_Its_Code()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Url("/_blazor/negotiate?negotiateVersion=1");
            scenario.SignedInWith(Fixture, "staff");
            scenario.StatusCodeShouldBe(403);
        });

        // Assert
        var problem = await result.ReadAsTextAsync();
        problem.Should().Contain("\"code\":\"forbidden\"");
    }

    private Task<IssuedApiKey> IssueAsync()
    {
        var member = new Caller(CallerKind.User, null, Key.Member);

        return Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Key.Name), member, Ct);
    }
}
