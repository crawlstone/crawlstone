using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Security.Accounts;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Crawlstone.Security.Handlers;

/// <summary>
/// Ends a session whose account changed its password or second factor, and answers 401 and 403.
/// A browser gets the sign-in or a page that names the missing group instead.
/// </summary>
public sealed class SessionCookieEvents(
    DashboardAccounts accounts, ILogger<SessionCookieEvents> logger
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
            var account = await accounts.FindAsync(context.Principal!.AccountId, context.HttpContext.RequestAborted);
            return account is not null && account.Stamp == context.Properties.Stamp;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "A session couldn't be checked, so it doesn't count for this request");
            return false;
        }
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
