using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.ApiKeys.Secrets;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Infrastructure.Security.Routes.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Routes;

// Asks every API route the Engine maps, so a new endpoint is checked without a test of its own
[Collection(nameof(ProductionTestCollection))]
public class RouteAccessTests(ProductionFixture fixture) : TestBase(fixture)
{
    private ApiKeyTestData Key => Data.Of<ApiKeyTestData>();

    private ApiKeyAdministration Keys => Host.Services.GetRequiredService<ApiKeyAdministration>();

    private Caller Member => new(CallerKind.User, null, Key.Member);

    private IReadOnlyList<AppRoute> Closed => [.. Host.Routes.Where(route => !route.IsAnonymous)];

    private IReadOnlyList<AppRoute> Api => [.. Closed.Where(route => route.IsApi)];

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

    private static Action<Scenario> Bearer(ApiKeySecret secret) => scenario => scenario.WithBearer(secret);

    private static bool IsUnauthorized(HttpResponse response) =>
        response.StatusCode == 401 && response.Headers.Location.Count == 0;
}
