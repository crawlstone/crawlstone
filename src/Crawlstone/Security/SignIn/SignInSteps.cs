using System.Security.Claims;
using Crawlstone.Security.Accounts;
using Crawlstone.Security.Options;
using Crawlstone.Security.Routes;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Crawlstone.Security.SignIn;

/// <summary>
/// The way to a session: the password or the provider, then a code for whoever turned the second factor on.
/// Each step returns the address the browser goes to next.
/// </summary>
public sealed class SignInSteps(DashboardAccounts accounts, IOptionsMonitor<IdentityProviderOptions> provider)
{
    public bool HasProvider => provider.CurrentValue.HasProvider;

    /// <summary>
    /// Whether nobody has ever signed in and no provider is set up, so the next visitor creates the local admin.
    /// </summary>
    // An account of the provider keeps it closed too, or a deployment that lost its settings would be up for grabs
    public async Task<bool> IsSetupOpenAsync(CancellationToken cancellationToken) =>
        !HasProvider && !await accounts.HasAnyAsync(cancellationToken);

    /// <summary>
    /// Goes on after the right password of the local admin.
    /// </summary>
    public async Task<string> EnterAsync(HttpContext context, DashboardAccount admin, string? returnUrl)
    {
        var next = LocalUrls.LocalOrHome(returnUrl);
        var person = PrincipalOf(admin);
        var properties = new AuthenticationProperties
        {
            Stamp = admin.Stamp
        };

        if (admin.HasSecondFactor()) return await AskForCodeAsync(context, person, properties, next);

        await context.SignInAsync(SignInSchemes.Session, person, properties);
        return next;
    }

    /// <summary>
    /// Keeps who passed the first step for a few minutes, until they enter the code.
    /// </summary>
    public async Task<string> AskForCodeAsync(
        HttpContext context, ClaimsPrincipal person, AuthenticationProperties properties, string returnUrl)
    {
        properties.RedirectUri = returnUrl;
        await SignInAnewAsync(context, SignInSchemes.Pending, person, properties);

        return AnonymousRoutes.SignInCode;
    }

    /// <summary>
    /// Who passed the first step, <c>null</c> for nobody or when their account changed since.
    /// </summary>
    public async Task<AuthenticationTicket?> FindPendingAsync(HttpContext context)
    {
        var pending = await context.AuthenticateAsync(SignInSchemes.Pending);
        if (pending.Ticket is not { } ticket) return null;

        var account = await accounts.FindAsync(ticket.Principal.AccountId, context.RequestAborted);

        return account is not null && account.Stamp == ticket.Properties.Stamp
            ? ticket
            : null;
    }

    /// <summary>
    /// Starts the session of somebody whose code was right.
    /// </summary>
    public async Task<string> FinishAsync(HttpContext context, AuthenticationTicket pending)
    {
        var next = LocalUrls.LocalOrHome(pending.Properties.RedirectUri);

        await context.SignOutAsync(SignInSchemes.Pending);
        await SignInAnewAsync(context, SignInSchemes.Session, pending.Principal, pending.Properties);

        return next;
    }

    // The times of the step before would end the next one with it
    private static Task SignInAnewAsync(
        HttpContext context, string scheme, ClaimsPrincipal person, AuthenticationProperties properties)
    {
        properties.IssuedUtc = null;
        properties.ExpiresUtc = null;

        return context.SignInAsync(scheme, person, properties);
    }

    private static ClaimsPrincipal PrincipalOf(DashboardAccount admin)
    {
        var name = new Claim(IdentityClaims.Name, admin.Name);
        var identity = new ClaimsIdentity([name], SignInSchemes.LocalAdmin, IdentityClaims.Name, roleType: null);

        return new ClaimsPrincipal(identity);
    }
}
