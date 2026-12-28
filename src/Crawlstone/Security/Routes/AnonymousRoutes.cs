using Crawlstone.Engine.Infrastructure.Security.Authorization;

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

    /// <summary>
    /// Where the first visitor of a new Crawlstone creates the local admin.
    /// </summary>
    public const string Setup = "/setup";

    public const string SignIn = "/sign-in";

    /// <summary>
    /// The second step of a sign-in, which asks for a code.
    /// </summary>
    public const string SignInCode = "/sign-in/code";

    /// <summary>
    /// Sends the browser to the identity provider.
    /// </summary>
    public const string SignInProvider = "/sign-in/provider";

    public const string AccessDenied = "/access-denied";

    public const string SignInFailed = "/sign-in-failed";

    public const string Error = "/error";
}
