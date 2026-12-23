using Crawlstone.Components.Shell.Navigation;
using Crawlstone.Infrastructure.Authorization;
using Crawlstone.Tests.Infrastructure.Authentication.Support;

namespace Crawlstone.Tests.Infrastructure.Authentication;

[Collection(nameof(ProductionTestCollection))]
public class DashboardAccessTests(ProductionFixture fixture) : TestBase(fixture)
{
    [Fact]
    public async Task Given_Nobody_Signed_In_A_Page_Sends_The_Browser_To_Authentik()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(NavEntries.Home);
            scenario.StatusCodeShouldBe(302);
        });

        // Assert
        var location = result.Context.Response.Headers.Location.ToString();
        location.Should().StartWith(ProductionFixture.AuthorizationEndpoint);
    }

    [Fact]
    public async Task Given_Nobody_Signed_In_An_Unknown_Api_Route_Answers_401_As_Problem_Json()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url("/api/v1/no-such-route");
            scenario.StatusCodeShouldBe(401);
        });

        // Assert
        result.Context.Response.ContentType.Should().StartWith("application/problem+json");
    }

    [Fact]
    public async Task Given_A_Session_With_The_Required_Group_The_Dashboard_Opens()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(NavEntries.Home);
            scenario.SignedInWith(Fixture, "staff", ProductionFixture.RequiredGroup);
        });

        // Assert
        var page = await result.ReadAsTextAsync();
        page.Should().Contain("""<!--Blazor:{"type":"server",""");
    }

    [Fact]
    public async Task Given_A_Session_Without_The_Required_Group_The_Browser_Goes_To_Access_Denied()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(NavEntries.Home);
            scenario.SignedInWith(Fixture, "staff");
            scenario.StatusCodeShouldBe(302);
        });

        // Assert
        result.Context.Response.Headers.Location.ToString().Should().Be(AnonymousRoutes.AccessDenied);
    }

    [Theory]
    [InlineData(AnonymousRoutes.AccessDenied, 403, "No access")]
    [InlineData(AnonymousRoutes.SignInFailed, 401, "Sign-in failed")]
    [InlineData(AnonymousRoutes.Error, 500, "Page failed to load")]
    public async Task Given_Nobody_Signed_In_A_Document_Answers_Itself(string route, int statusCode, string heading)
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(route);
            scenario.StatusCodeShouldBe(statusCode);
        });

        // Assert
        var document = await result.ReadAsTextAsync();
        document.Should().Contain($"<h1>{heading}</h1>");
    }

    [Fact]
    public async Task Given_No_Antiforgery_Token_Sign_Out_Is_Refused()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Url(AnonymousRoutes.SignOut);
            scenario.SignedInWith(Fixture, ProductionFixture.RequiredGroup);
            scenario.StatusCodeShouldBe(400);
        });

        // Assert
        result.Context.Response.Headers.SetCookie.Should().BeEmpty();
    }
}
