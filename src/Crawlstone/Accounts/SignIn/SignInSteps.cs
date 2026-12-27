using System.Security.Claims;
using Crawlstone.Accounts.Storage;
using Crawlstone.Security.Options;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Crawlstone.Accounts.SignIn;

/// <summary>
/// The local admin's way to a session: the password, then a code if they turned the second factor on.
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

        if (!admin.HasSecondFactor())
        {
            await context.SignInAsync(SignInSchemes.Session, person, properties);
            return next;
        }

        // Kept for a few minutes, until they enter the code
        properties.RedirectUri = next;
        await context.SignInAsync(SignInSchemes.Pending, person, properties);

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

        // The times of the first step would end the session within minutes
        pending.Properties.IssuedUtc = null;
        pending.Properties.ExpiresUtc = null;

        await context.SignOutAsync(SignInSchemes.Pending);
        await context.SignInAsync(SignInSchemes.Session, pending.Principal, pending.Properties);

        return next;
    }

    private static ClaimsPrincipal PrincipalOf(DashboardAccount admin)
    {
        var name = new Claim(IdentityClaims.Name, admin.Name);
        var identity = new ClaimsIdentity([name], SignInSchemes.LocalAdmin, IdentityClaims.Name, roleType: null);

        return new ClaimsPrincipal(identity);
    }
}
