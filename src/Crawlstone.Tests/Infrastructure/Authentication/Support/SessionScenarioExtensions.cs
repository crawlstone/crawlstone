using System.Security.Claims;
using Crawlstone.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Tests.Infrastructure.Authentication.Support;

public static class SessionScenarioExtensions
{
    extension(Scenario scenario)
    {
        // Sends the cookie a sign-in at Authentik with these groups would have left
        public void SignedInWith(FixtureBase fixture, params string[] groups)
        {
            var options = fixture.Host.Services
                .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
                .Get(AuthenticationSchemes.Session);

            var ticket = TicketFor(fixture.Clock.GetUtcNow(), groups);
            var cookie = $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}";

            scenario.WithRequestHeader("Cookie", cookie);
        }
    }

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

        var identity = new ClaimsIdentity(claims, AuthenticationSchemes.Session, IdentityClaims.Name, roleType: null);
        return new AuthenticationTicket(new ClaimsPrincipal(identity), properties, AuthenticationSchemes.Session);
    }
}
