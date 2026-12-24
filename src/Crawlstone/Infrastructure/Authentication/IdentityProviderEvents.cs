using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Crawlstone.Infrastructure.Authentication;

// Keeps only the id token, sends the browser back to this host alone, and signs out without an end session too
public sealed class IdentityProviderEvents(ILogger<IdentityProviderEvents> logger) : OpenIdConnectEvents
{
    public override Task TicketReceived(TicketReceivedContext context)
    {
        KeepOnlyTheIdToken(context.Properties!);

        // A page challenge keeps the requested path as the way back, and `//host/path` would leave this host
        context.ReturnUri = LocalUrls.LocalOrHome(context.ReturnUri);

        return Task.CompletedTask;
    }

    public override Task RedirectToIdentityProviderForSignOut(RedirectContext context)
    {
        if (HasEndSession(context)) return Task.CompletedTask;

        context.Response.Redirect(context.Properties.RedirectUri!);
        context.HandleResponse();

        return Task.CompletedTask;
    }

    // A page of its own, since any page of the dashboard would send the browser straight back to Authentik
    public override Task RemoteFailure(RemoteFailureContext context)
    {
        logger.LogWarning(context.Failure, "A sign-in at the identity provider failed");

        context.Response.Redirect(AnonymousRoutes.SignInFailed);
        context.HandleResponse();

        return Task.CompletedTask;
    }

    // Sign-out hands the id token back to Authentik; nothing calls an API with the access token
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
