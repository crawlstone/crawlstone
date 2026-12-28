using System.Security.Claims;
using System.Text.Encodings.Web;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Usage;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Crawlstone.Engine.ApiKeys.Secrets;

/// <summary>
/// Authenticates a request by its API key, the scheme <c>Crawlstone.ApiKey</c>.
/// A revoked key is refused at once on every instance.
/// </summary>
public sealed class ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory loggers, UrlEncoder encoder,
    ApiKeyStorage storage, ApiKeyUsageLog usages)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, loggers, encoder)
{
    // The same for every reason, and the framework logs it, so it names none
    private static readonly AuthenticateResult Refused = AuthenticateResult.Fail("The API key is not valid.");

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (ApiKeyHeaders.ReadFrom(Request) is not { } text) return AuthenticateResult.NoResult();
        if (ApiKeySecret.Parse(text) is not { } secret) return Refused;

        // Postgres on every request instead of a cache; a mistyped key is refused by its checksum before
        var stored = await storage.FindAsync(secret, Context.RequestAborted);
        if (stored?.Open(secret, TimeProvider.GetUtcNow()) is not { } key) return Refused;

        usages.Record(key.Id);

        var principal = new ClaimsPrincipal(new ApiKeyIdentity(key));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }

    // The error handling writes the body, in the shape of the API that was called
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.Append(HeaderNames.WWWAuthenticate, "Bearer");

        return Task.CompletedTask;
    }
}
