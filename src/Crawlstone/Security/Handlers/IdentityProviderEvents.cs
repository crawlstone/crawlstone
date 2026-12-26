using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Security.Accounts;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Crawlstone.Security.Handlers;

/// <summary>
/// Keeps only the ID token, sends the browser back to this host alone and signs out without an end session too.
/// </summary>
public sealed class IdentityProviderEvents(
    DashboardAccounts accounts, ILogger<IdentityProviderEvents> logger
) : OpenIdConnectEvents
{
    public override async Task TicketReceived(TicketReceivedContext context)
    {
        KeepOnlyTheIdToken(context.Properties!);

        // A page challenge keeps the requested path as the way back, and `//host/path` would leave this host
        context.ReturnUri = LocalUrls.LocalOrHome(context.ReturnUri);

        await RememberAsync(context);
    }

    // A second factor is the provider's to ask for; the account keeps the setup closed
    private async Task RememberAsync(TicketReceivedContext context)
    {
        var person = context.Principal!;
        var account = await accounts.FindOrCreateAsync(
            person.AccountId, person.Identity?.Name ?? "Unknown", context.HttpContext.RequestAborted);

        context.Properties!.Stamp = account.Stamp;
    }

    public override Task RedirectToIdentityProviderForSignOut(RedirectContext context)
    {
        if (HasEndSession(context)) return Task.CompletedTask;

        context.Response.Redirect(context.Properties.RedirectUri!);
        context.HandleResponse();

        return Task.CompletedTask;
    }

    // A page of its own, since any page of the dashboard would send the browser straight back to the provider
    public override Task RemoteFailure(RemoteFailureContext context)
    {
        logger.LogWarning(context.Failure, "A sign-in at the identity provider failed");

        context.Response.Redirect(AnonymousRoutes.SignInFailed);
        context.HandleResponse();

        return Task.CompletedTask;
    }

    // Sign-out hands the id token back to the provider; nothing calls an API with the access token
    private static void KeepOnlyTheIdToken(AuthenticationProperties properties)
    {
        var idToken = properties
            .GetTokens()
            .Where(token => token.Name == OpenIdConnectParameterNames.IdToken)
            .ToList();

        properties.StoreTokens(idToken);
    }

    // The handler addresses the sign-out to the end-session endpoint of the provider's metadata, empty without one
    private static bool HasEndSession(RedirectContext context) =>
        !string.IsNullOrEmpty(context.ProtocolMessage.IssuerAddress);
}
