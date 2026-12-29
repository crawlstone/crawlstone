using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Crawlstone.Security.Handlers;

/// <summary>
/// Ends a session whose account signed out or changed its password or second factor, and answers 401 and 403.
/// A browser gets the sign-in or a page that names the missing group instead.
/// </summary>
public sealed class SessionCookieEvents(
    ISessionAccounts accounts, ILogger<SessionCookieEvents> logger
) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        if (!await IsCurrentAsync(context)) context.RejectPrincipal();
    }

    // Closed without a database too: throwing here would fail the error page as well
    private async Task<bool> IsCurrentAsync(CookieValidatePrincipalContext context)
    {
        try
        {
            var stamp = await accounts.FindStampAsync(
                context.Principal!.AccountId, context.HttpContext.RequestAborted);

            return stamp is not null && stamp == context.Properties.Stamp;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "A session couldn't be checked, so it doesn't count for this request");
            return false;
        }
    }

    // Or a copy of the cookie would stay valid; not with the request's token, since the browser may be gone already
    public override async Task SigningOut(CookieSigningOutContext context)
    {
        var person = context.HttpContext.User;
        if (person.Identity?.IsAuthenticated is true)
            await accounts.EndSessionsAsync(person.AccountId, CancellationToken.None);
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        if (PageRequests.IsPage(context.Request))
        {
            var request = context.Request;
            context.Response.Redirect(SignInAddress.For($"{request.Path}{request.QueryString}"));
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        }

        return Task.CompletedTask;
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        if (PageRequests.IsPage(context.Request))
        {
            context.Response.Redirect(AnonymousRoutes.AccessDenied);
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        }

        return Task.CompletedTask;
    }
}
