using Crawlstone.Engine.Infrastructure.Authorization;

namespace Crawlstone.Security.Routes;

/// <summary>
/// The sign-in's own routes, which answer without a session.
/// </summary>
public static class AnonymousRoutes
{
    // The OpenID Connect handler answers these two inside the authentication middleware, so no endpoint maps them
    public const string SignInCallback = "/signin-oidc";

    public const string SignOutCallback = "/signout-callback-oidc";

    public const string SignOut = "/auth/sign-out";

    public const string AccessDenied = "/access-denied";

    public const string SignInFailed = "/sign-in-failed";

    public const string Error = "/error";
}
