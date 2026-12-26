using System.Security.Claims;
using Crawlstone.Common.Navigation;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Crawlstone.Tests.Security.Support;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Tests.Security;

[Collection(nameof(ProductionTestCollection))]
public class DashboardAccessTests(ProductionFixture fixture) : TestBase(fixture)
{
    [Fact]
    public async Task Given_Nobody_Signed_In_A_Page_Sends_The_Browser_To_The_Sign_In()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(NavEntries.Home);
            scenario.StatusCodeShouldBe(302);
        });

        // Assert
        var location = result.Context.Response.Headers.Location.ToString();
        location.Should().Be(AnonymousRoutes.SignIn);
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

    [Fact]
    public async Task Given_A_Session_Of_No_Account_It_Has_Ended()
    {
        // Arrange
        var cookies = Host.Services
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(SignInSchemes.Session);
        var claims = new[]
        {
            new Claim(IdentityClaims.SubjectId, AggregateId.ToString()),
            new Claim(IdentityClaims.Groups, ProductionFixture.RequiredGroup)
        };
        var person = new ClaimsPrincipal(new ClaimsIdentity(claims, "Federation"));
        var ticket = new AuthenticationTicket(person, SignInSchemes.Session);

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(NavEntries.Home);
            scenario.WithRequestHeader("Cookie", $"{cookies.Cookie.Name}={cookies.TicketDataFormat.Protect(ticket)}");
            scenario.StatusCodeShouldBe(302);
        });

        // Assert
        result.Context.Response.Headers.Location.ToString().Should().Be(AnonymousRoutes.SignIn);
    }
}
