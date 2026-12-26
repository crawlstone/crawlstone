using System.Security.Claims;
using Crawlstone.Security.Accounts;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Tests.Security.Support;

public static class SessionScenarioExtensions
{
    extension(Scenario scenario)
    {
        // Sends the cookie a sign-in at the provider with these groups would have left
        public void SignedInWith(FixtureBase fixture, params string[] groups)
        {
            var options = fixture.Host.Services
                .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
                .Get(SignInSchemes.Session);

            var ticket = TicketFor(fixture.Clock.GetUtcNow(), groups);
            ticket.Properties.Stamp = StampOf(fixture, ticket.Principal);
            var cookie = $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}";

            scenario.WithRequestHeader("Cookie", cookie);
        }
    }

    // A scenario is set up synchronously
    private static string StampOf(FixtureBase fixture, ClaimsPrincipal person) =>
        fixture.Host.Services
            .GetRequiredService<DashboardAccounts>()
            .FindOrCreateAsync(person.AccountId, "Test user", cancellationToken: default)
            .GetAwaiter()
            .GetResult()
            .Stamp;

    private static AuthenticationTicket TicketFor(DateTimeOffset now, string[] groups)
    {
        Claim[] claims =
        [
            new(IdentityClaims.SubjectId, "test-user"),
            new(IdentityClaims.Name, "Test user"),
            .. groups.Select(group => new Claim(IdentityClaims.Groups, group))
        ];

        var properties = new AuthenticationProperties
        {
            IssuedUtc = now,
            ExpiresUtc = now.AddHours(1)
        };

        var identity = new ClaimsIdentity(claims, SignInSchemes.Session, IdentityClaims.Name, roleType: null);
        return new AuthenticationTicket(new ClaimsPrincipal(identity), properties, SignInSchemes.Session);
    }
}
