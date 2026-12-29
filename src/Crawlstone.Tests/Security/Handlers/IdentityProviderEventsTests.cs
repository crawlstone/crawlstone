using System.Security.Claims;
using Crawlstone.Accounts.SignIn;
using Crawlstone.Accounts.Storage;
using Crawlstone.Common.Navigation;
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
    public async Task The_Session_Starts_With_The_Stamp_Of_Their_Account()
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
    public async Task Given_A_Person_Of_The_Provider_Signing_Out_Ends_Their_Session_In_Every_Browser()
    {
        // Arrange
        var person = PersonOf(AggregateId.ToString(), "https://identity.example/crawlstone");
        var before = await Accounts.FindOrCreateAsync(person.AccountId, "Anna", Ct);
        var http = NewHttp();
        await http.SignInAsync(SignInSchemes.Session, person, new AuthenticationProperties { Stamp = before.Stamp });
        var browser = NewBrowser(http.Response);
        var other = browser.Copy();

        // Act
        await browser.SignOutAsync();
        var home = await other.GetAsync(NavEntries.Home);
        var after = await Accounts.FindAsync(person.AccountId, Ct);

        // Assert
        home.Location.Should().Be(AnonymousRoutes.SignIn);
        after!.Stamp.Should().NotBe(before.Stamp);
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

    private TicketReceivedContext ReceivedFor(string subject)
    {
        var http = NewHttp();
        var scheme = new AuthenticationScheme(
            SignInSchemes.IdentityProvider, displayName: null, typeof(OpenIdConnectHandler));
        var person = PersonOf(subject, "https://identity.example/crawlstone");
        var ticket = new AuthenticationTicket(person, new AuthenticationProperties(), scheme.Name);

        return new TicketReceivedContext(http, scheme, new OpenIdConnectOptions(), ticket)
        {
            ReturnUri = NavEntries.Home
        };
    }

    private static ClaimsPrincipal PersonOf(string subject, string issuer)
    {
        var claim = new Claim(IdentityClaims.SubjectId, subject, ClaimValueTypes.String, issuer);
        return new ClaimsPrincipal(new ClaimsIdentity([claim], "Federation"));
    }
}
