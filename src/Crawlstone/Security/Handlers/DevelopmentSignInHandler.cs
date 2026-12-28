using System.Security.Claims;
using System.Text.Encodings.Web;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Security.Options;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Crawlstone.Security.Handlers;

/// <summary>
/// Signs every request in as a fake admin, so the dashboard runs without a provider on a developer's machine.
/// </summary>
public sealed class DevelopmentSignInHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory loggers,
    UrlEncoder encoder,
    IHostEnvironment environment,
    IOptions<IdentityProviderOptions> provider
) : AuthenticationHandler<AuthenticationSchemeOptions>(options, loggers, encoder)
{
    public const string AdminName = "Development admin";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // SignInModes never registers it elsewhere; this holds even if someone registers it by hand
        if (!environment.IsDevelopment()) return Task.FromResult(AuthenticateResult.NoResult());

        var ticket = new AuthenticationTicket(CreateAdmin(), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private ClaimsPrincipal CreateAdmin()
    {
        Claim[] claims =
        [
            new(IdentityClaims.SubjectId, "development-admin"),
            new(IdentityClaims.Name, AdminName),
            new(provider.Value.GroupsClaim, provider.Value.RequiredGroup)
        ];

        var identity = new ClaimsIdentity(claims, Scheme.Name, IdentityClaims.Name, roleType: null);
        return new ClaimsPrincipal(identity);
    }
}
