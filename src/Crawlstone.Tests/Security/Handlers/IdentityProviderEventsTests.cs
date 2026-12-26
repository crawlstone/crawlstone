using System.Security.Claims;
using Crawlstone.Common.Navigation;
using Crawlstone.Components.Pages;
using Crawlstone.Security.Accounts;
using Crawlstone.Security.Handlers;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Crawlstone.Tests.Security.Support;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Security.Handlers;

// A person whom the provider has just signed in, before the handler starts their session
[Collection(nameof(ProductionTestCollection))]
public class IdentityProviderEventsTests(ProductionFixture fixture) : TestBase(fixture)
{
    private DashboardAccounts Accounts => Host.Services.GetRequiredService<DashboardAccounts>();

    [Fact]
    public async Task Given_No_Second_Factor_The_Session_May_Start()
    {
        // Arrange
        var context = ReceivedFor(AggregateId.ToString());

        // Act
        await ReceiveAsync(context);
        var account = await Accounts.FindAsync(context.Principal!.AccountId, Ct);

        // Assert
        context.Result.Should().BeNull();
        context.Properties!.Stamp.Should().Be(account!.Stamp);
    }

    [Fact]
    public async Task Given_A_Second_Factor_The_Code_Comes_First()
    {
        // Arrange
        var context = ReceivedFor(AggregateId.ToString());
        var account = await Accounts.FindOrCreateAsync(context.Principal!.AccountId, "Anna Gruber", Ct);
        await Accounts.TurnOnAsync(account.Id, AuthenticatorKey.Create(), Ct);

        // Act
        await ReceiveAsync(context);

        // Assert
        var cookies = context.Response.Headers.SetCookie.ToString();
        context.Result!.Handled.Should().BeTrue();
        context.Response.Headers.Location.ToString().Should().Be(AnonymousRoutes.SignInCode);
        cookies.Should().Contain("crawlstone-pending");
        cookies.Should().NotContain("crawlstone-session");
    }

    [Theory]
    [InlineData(ProductionFixture.RequiredGroup, 200)]
    [InlineData("staff", 302)]
    public async Task Given_The_Code_The_Group_Still_Decides(string group, int statusCode)
    {
        // Arrange
        var key = AuthenticatorKey.Create();
        var context = ReceivedFor(AggregateId.ToString(), group);
        var account = await Accounts.FindOrCreateAsync(context.Principal!.AccountId, "Anna Gruber", Ct);
        await Accounts.TurnOnAsync(account.Id, key, Ct);
        await ReceiveAsync(context);
        var browser = NewBrowser(context.Response);

        // Act
        var answer = await browser.SubmitAsync(AnonymousRoutes.SignInCode, new Dictionary<string, string>
        {
            [SignInCodeDocument.CodeField] = key.CodeAt(Fixture.Clock.GetUtcNow())
        });
        var home = await browser.GetAsync(NavEntries.Home);

        // Assert
        home.StatusCode.Should().Be(statusCode);
        answer.Location.Should().Be(NavEntries.Home);
    }

    [Fact]
    public async Task Given_The_Local_Admin_Signing_Out_Leaves_The_Provider_Alone()
    {
        // Arrange
        var admin = await Accounts.CreateAdminAsync("admin", "correct horse battery", Ct);
        var http = NewHttp();
        await Host.Services.GetRequiredService<SignInSteps>().EnterAsync(http, admin!, NavEntries.Home);
        var browser = NewBrowser(http.Response);

        // Act
        var answer = await browser.SignOutAsync();
        var home = await browser.GetAsync(NavEntries.Home);
        await WipeAsync<DashboardAccount>();

        // Assert
        answer.Location.Should().Be(NavEntries.Home);
        home.Location.Should().Be(AnonymousRoutes.SignIn);
    }

    [Fact]
    public void Given_The_Same_Subject_At_Two_Providers_They_Are_Two_Accounts()
    {
        // Act
        var one = PersonOf("1", "https://one.example").AccountId;
        var other = PersonOf("1", "https://other.example").AccountId;

        // Assert
        one.Should().NotBe(other);
    }

    private Task ReceiveAsync(TicketReceivedContext context) =>
        Host.Services.GetRequiredService<IdentityProviderEvents>().TicketReceived(context);

    private TestBrowser NewBrowser(HttpResponse signedIn)
    {
        var browser = new TestBrowser(Host, $"{Data.Of<SignInTestData>().Network}::1");
        browser.Keep(signedIn);

        return browser;
    }

    // With a scope of its own, or the cookie handler would keep writing to the first request
    private DefaultHttpContext NewHttp()
    {
        var http = new DefaultHttpContext
        {
            RequestServices = Host.Services.CreateScope().ServiceProvider
        };
        http.Request.Scheme = Uri.UriSchemeHttps;

        return http;
    }

    private TicketReceivedContext ReceivedFor(string subject, string group = ProductionFixture.RequiredGroup)
    {
        var http = NewHttp();
        var scheme = new AuthenticationScheme(
            SignInSchemes.IdentityProvider, displayName: null, typeof(OpenIdConnectHandler));
        var person = PersonOf(subject, "https://identity.example/crawlstone", group);
        var ticket = new AuthenticationTicket(person, new AuthenticationProperties(), scheme.Name);

        return new TicketReceivedContext(http, scheme, new OpenIdConnectOptions(), ticket)
        {
            ReturnUri = NavEntries.Home
        };
    }

    private static ClaimsPrincipal PersonOf(
        string subject, string issuer, string group = ProductionFixture.RequiredGroup)
    {
        Claim[] claims =
        [
            new(IdentityClaims.SubjectId, subject, ClaimValueTypes.String, issuer),
            new(IdentityClaims.Groups, group, ClaimValueTypes.String, issuer)
        ];

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Federation"));
    }
}
