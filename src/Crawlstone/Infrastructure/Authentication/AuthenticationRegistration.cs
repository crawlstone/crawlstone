using Crawlstone.Infrastructure.Authorization;
using Crawlstone.Infrastructure.Http;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Crawlstone.Infrastructure.Authentication;

public static class AuthenticationRegistration
{
    // A sign-in alone reads the groups, so nobody keeps the dashboard longer than this after losing the group
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(12);

    extension(WebApplicationBuilder builder)
    {
        // Authentik's code flow with a session cookie, or the fake admin where SignInModes allows it
        public WebApplicationBuilder AddCrawlstoneAuthentication()
        {
            var cookies = CookieSecurity.For(builder.Environment);
            var mode = SignInModes.ModeOf(builder.Configuration, builder.Environment);

            var authentik = builder.Services
                .AddOptions<AuthentikOptions>()
                .Bind(builder.Configuration.GetSection(AuthentikOptions.Section));

            builder.Services.AddAntiforgery(options =>
                cookies.Apply(options.Cookie, "crawlstone-antiforgery", SameSiteMode.Strict));

            if (mode is SignInMode.Development)
            {
                builder.Services.AddDevelopmentSignIn();
                return builder;
            }

            builder.Services.AddSingleton<IValidateOptions<AuthentikOptions>, AuthentikValidation>();
            authentik.ValidateOnStart();

            builder.Services.AddAuthentikSignIn(cookies);
            return builder;
        }
    }

    extension(IServiceCollection services)
    {
        private void AddDevelopmentSignIn() =>
            services
                .AddAuthentication(AuthenticationSchemes.Caller)
                .AddPolicyScheme(AuthenticationSchemes.Caller, displayName: null, ConfigureDevelopmentCaller)
                .AddScheme<AuthenticationSchemeOptions, DevelopmentSignInHandler>(
                    AuthenticationSchemes.Development, configureOptions: null);

        private void AddAuthentikSignIn(CookieSecurity cookies)
        {
            services
                .AddAuthentication(ConfigureDefaults)
                .AddPolicyScheme(AuthenticationSchemes.Caller, displayName: null, ConfigureCaller)
                .AddCookie(AuthenticationSchemes.Session, options => ConfigureSession(options, cookies))
                .AddOpenIdConnect(AuthenticationSchemes.IdentityProvider, ConfigureProtocol)
                .AddPolicyScheme(AuthenticationSchemes.Challenge, displayName: null, ConfigureChallenge);

            services
                .AddOptions<OpenIdConnectOptions>(AuthenticationSchemes.IdentityProvider)
                .Configure<IOptions<AuthentikOptions>>(ConfigureProvider);

            services.AddSingleton<SessionCookieEvents>();
            services.AddSingleton<IdentityProviderEvents>();
        }
    }

    extension(WebApplication app)
    {
        // Anonymous, so a person without the required group can sign out too
        public WebApplication MapCrawlstoneAuthentication()
        {
            app
                .MapPost(AnonymousRoutes.SignOut, SignOutEndpoint.PostAsync)
                .AllowAnonymous();

            return app;
        }
    }

    private static void ConfigureDefaults(AuthenticationOptions options)
    {
        options.DefaultScheme = AuthenticationSchemes.Caller;
        options.DefaultChallengeScheme = AuthenticationSchemes.Challenge;
    }

    private static void ConfigureSession(CookieAuthenticationOptions options, CookieSecurity cookies)
    {
        cookies.Apply(options.Cookie, "crawlstone-session", SameSiteMode.Lax);
        options.SlidingExpiration = false;
        options.ExpireTimeSpan = SessionLifetime;
        options.EventsType = typeof(SessionCookieEvents);
    }

    // The code flow with PKCE, and claims under their id token names
    private static void ConfigureProtocol(OpenIdConnectOptions options)
    {
        options.UsePkce = true;
        options.MapInboundClaims = false;
        options.DisableTelemetry = true;
        options.SignInScheme = AuthenticationSchemes.Session;
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.CallbackPath = AnonymousRoutes.SignInCallback;
        options.SignedOutCallbackPath = AnonymousRoutes.SignOutCallback;
        options.TokenValidationParameters.NameClaimType = IdentityClaims.Name;
        options.EventsType = typeof(IdentityProviderEvents);

        // Into the session cookie, which IdentityProviderEvents trims to the id token
        options.SaveTokens = true;

        // Off until front-channel logout is set up: a GET of /signout-oidc ends a session whose id token has no sid
        options.RemoteSignOutPath = PathString.Empty;
    }

    private static void ConfigureProvider(OpenIdConnectOptions options, IOptions<AuthentikOptions> authentik)
    {
        var settings = authentik.Value;

        options.Authority = settings.Authority;
        options.ClientId = settings.ClientId;
        options.ClientSecret = settings.ClientSecret;
        options.Scope.Clear();

        foreach (var scope in settings.Scope.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            options.Scope.Add(scope);
        }
    }

    private static void ConfigureCaller(PolicySchemeOptions options) => options.ForwardDefaultSelector = CallerSchemeOf;

    private static void ConfigureDevelopmentCaller(PolicySchemeOptions options) =>
        options.ForwardDefaultSelector = DevelopmentCallerSchemeOf;

    private static void ConfigureChallenge(PolicySchemeOptions options) =>
        options.ForwardDefaultSelector = ChallengeSchemeOf;

    // By path, so a cookie is never read for the API, where no antiforgery token would protect it
    private static string CallerSchemeOf(HttpContext context) =>
        ApiRoutes.IsApi(context.Request)
            ? AuthenticationSchemes.ApiKey
            : AuthenticationSchemes.Session;

    // The fake admin signs every request in but one that shows a key; Policies.Api still asks for the key
    private static string DevelopmentCallerSchemeOf(HttpContext context) =>
        ApiRoutes.IsApi(context.Request) && HasKey(context.Request)
            ? AuthenticationSchemes.ApiKey
            : AuthenticationSchemes.Development;

    // A browser asking for a page goes to Authentik, a program that shows a key there gets its 401
    private static string ChallengeSchemeOf(HttpContext context)
    {
        if (ApiRoutes.IsApi(context.Request) || HasKey(context.Request)) return AuthenticationSchemes.ApiKey;

        return PageRequests.IsPage(context.Request)
            ? AuthenticationSchemes.IdentityProvider
            : AuthenticationSchemes.Session;
    }

    private static bool HasKey(HttpRequest request) => ApiKeyHeaders.ReadFrom(request) is not null;
}
