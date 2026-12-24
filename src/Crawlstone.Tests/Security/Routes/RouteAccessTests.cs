using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Tests.Features.ApiKeys.Support;
using Crawlstone.Tests.Infrastructure.Authentication.Support;
using Crawlstone.Tests.Security.Routes.Support;
using Crawlstone.Tests.Testing.Conventions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Security.Routes;

// Asks every route the app maps in Production, so a new endpoint is checked without a test of its own
[Collection(nameof(ProductionTestCollection))]
public class RouteAccessTests(ProductionFixture fixture) : TestBase(fixture)
{
    // Who adds a route here says why at its [AllowAnonymous]
    private static readonly string[] Anonymous =
    [
        "GET /access-denied",
        "GET /api/v1/status",
        "GET /error",
        "GET /files/{token}",
        "GET /health/live",
        "GET /health/ready",
        "GET /sign-in-failed",
        "POST /auth/sign-out",
        "POST /health/live",
        "POST /health/ready"
    ];

    private ApiKeyTestData Key => Data.Of<ApiKeyTestData>();

    private ApiKeyAdministration Keys => Host.Services.GetRequiredService<ApiKeyAdministration>();

    private Caller Member => new(CallerKind.User, null, Key.Member);

    private IReadOnlyList<AppRoute> Closed => [.. Host.Routes.Where(route => !route.IsAnonymous)];

    private IReadOnlyList<AppRoute> Api => [.. Closed.Where(route => route.IsApi)];

    private IReadOnlyList<AppRoute> Dashboard => [.. Closed.Where(route => !route.IsApi)];

    [Fact]
    public void Only_The_Listed_Routes_Are_Open_To_Everyone()
    {
        // Act
        var open = Host.Routes
            .Where(route => route is { IsAnonymous: true, IsStaticAsset: false })
            .Select(route => route.ToString());

        // Assert
        open.Should().BeEquivalentTo(Anonymous);
    }

    [Fact]
    public async Task Given_Nobody_Every_Other_Route_Is_Closed()
    {
        // Act
        var open = await OpenAsync(Closed, _ => { }, IsClosedToNobody);

        // Assert
        open.Should().BeEmpty(Listings.Of(open));
    }

    [Fact]
    public async Task Given_A_Members_Session_Every_Api_Route_Answers_401()
    {
        // Act
        var open = await OpenAsync(Api, SignIn(ProductionFixture.RequiredGroup), IsUnauthorized);

        // Assert
        open.Should().BeEmpty(Listings.Of(open));
    }

    [Fact]
    public async Task Given_A_Session_Without_The_Group_Every_Other_Route_Is_Refused()
    {
        // Act
        var open = await OpenAsync(Dashboard, SignIn("staff"), IsRefused);

        // Assert
        open.Should().BeEmpty(Listings.Of(open));
    }

    [Fact]
    public async Task Given_A_Key_Every_Route_Of_The_Dashboard_Answers_401()
    {
        // Arrange
        var issued = await Keys.IssueAsync(new IssueApiKey(Key.Name), Member, Ct);

        // Act
        var open = await OpenAsync(Dashboard, Bearer(issued.Secret), IsUnauthorized);

        // Assert
        open.Should().BeEmpty(Listings.Of(open));
    }

    [Fact]
    public async Task Given_A_Revoked_Key_Every_Api_Route_Answers_401()
    {
        // Arrange
        var issued = await Keys.IssueAsync(new IssueApiKey(Key.Name), Member, Ct);
        await Keys.RevokeAsync(issued.Id, Member, Ct);

        // Act
        var open = await OpenAsync(Api, Bearer(issued.Secret), IsUnauthorized);

        // Assert
        open.Should().BeEmpty(Listings.Of(open));
    }

    [Fact]
    public async Task Given_An_Expired_Key_Every_Api_Route_Answers_401()
    {
        // Arrange
        var end = Fixture.Clock.GetUtcNow().AddMinutes(1);
        var issued = await Keys.IssueAsync(new IssueApiKey(Key.Name, ExpiresAt: end), Member, Ct);
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        // Act
        var open = await OpenAsync(Api, Bearer(issued.Secret), IsUnauthorized);

        // Assert
        open.Should().BeEmpty(Listings.Of(open));
    }

    // The sign-out checks the token itself, since its route is anonymous
    [Fact]
    public void Every_Route_That_A_Session_May_Change_Something_By_Checks_Antiforgery()
    {
        // Act
        var forgotten = Dashboard
            .Where(route => route is { IsUnsafe: true, IsCircuit: false, ChecksAntiforgery: false })
            .ToList();

        // Assert
        forgotten.Should().BeEmpty(Listings.Of(forgotten));
    }

    [Fact]
    public async Task Given_A_Members_Session_Without_An_Antiforgery_Token_No_Form_Is_Taken()
    {
        // Arrange
        var forms = Dashboard
            .Where(route => route is { IsUnsafe: true, IsCircuit: false })
            .ToList();

        // Act
        var open = await OpenAsync(forms, PostForm, IsForgery);

        // Assert
        forms.Should().NotBeEmpty();
        open.Should().BeEmpty(Listings.Of(open));
    }

    // The routes that answer otherwise than they should, with what they answered
    private async Task<IReadOnlyList<string>> OpenAsync(
        IReadOnlyList<AppRoute> routes, Action<Scenario> asCaller, Func<HttpResponse, bool> isClosed)
    {
        var open = new List<string>();
        routes.Should().NotBeEmpty();

        foreach (var route in routes)
        {
            var response = await AskAsync(route, asCaller);
            if (!isClosed(response)) open.Add($"{route} answers {response.StatusCode}");
        }

        return open;
    }

    private async Task<HttpResponse> AskAsync(AppRoute route, Action<Scenario> asCaller)
    {
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(route.Path);
            scenario.ConfigureHttpContext(context => context.Request.Method = route.Method);
            asCaller(scenario);
            scenario.IgnoreStatusCode();
        });

        return result.Context.Response;
    }

    private Action<Scenario> SignIn(string group) => scenario => scenario.SignedInWith(Fixture, group);

    private static Action<Scenario> Bearer(ApiKeySecret secret) => scenario => scenario.WithBearer(secret);

    private void PostForm(Scenario scenario)
    {
        scenario.SignedInWith(Fixture, ProductionFixture.RequiredGroup);
        scenario.ConfigureHttpContext(context =>
        {
            context.Request.ContentType = "application/x-www-form-urlencoded";
            context.Request.Body = new MemoryStream("a=b"u8.ToArray());
        });
    }

    private static bool IsUnauthorized(HttpResponse response) =>
        response.StatusCode == 401 && response.Headers.Location.Count == 0;

    private static bool IsClosedToNobody(HttpResponse response) =>
        IsUnauthorized(response) || LeadsTo(response, ProductionFixture.AuthorizationEndpoint);

    private static bool IsRefused(HttpResponse response) =>
        response.StatusCode == 403 || LeadsTo(response, "/access-denied");

    // Blazor answers 400 to a form without a name too, so the refused token has to be on record
    private static bool IsForgery(HttpResponse response) =>
        response.StatusCode == 400
        && response.HttpContext.Features.Get<IAntiforgeryValidationFeature>() is { IsValid: false };

    private static bool LeadsTo(HttpResponse response, string address) =>
        response.StatusCode == 302 && response.Headers.Location.ToString().StartsWith(address);
}
