using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Infrastructure.Validation;
using Crawlstone.Infrastructure.Authorization;
using FluentValidation;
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

    // Authentik's code flow with a session cookie, or the fake admin where SignInModes allows it
    public static WebApplicationBuilder AddCrawlstoneAuthentication(this WebApplicationBuilder builder)
    {
        var cookies = CookieSecurity.For(builder.Environment);
        var mode = SignInModes.ModeOf(builder.Configuration, builder.Environment);

        builder.Services.AddAntiforgery(options =>
            cookies.Apply(options.Cookie, "crawlstone-antiforgery", SameSiteMode.Strict));

        if (mode is SignInMode.Development)
        {
            // Unchecked: the fake admin needs no provider, only the group
            builder.Services
                .AddOptions<AuthentikOptions>()
                .BindConfiguration(AuthentikOptions.Section);

            builder.Services.AddDevelopmentSignIn();
            return builder;
        }

        builder.Services.AddSingleton<IValidator<AuthentikOptions>, AuthentikOptionsValidator>();
        builder.Services.AddOptionsWithFluentValidation<AuthentikOptions>(AuthentikOptions.Section);
        builder.Services.AddEditableSection<AuthentikOptions>(AuthentikSettings.SectionFor(builder.Configuration));

        builder.Services.AddAuthentikSignIn(cookies);
        return builder;
    }

    private static void AddDevelopmentSignIn(this IServiceCollection services) =>
        services
            .AddAuthentication(SignInSchemes.Caller)
            .AddPolicyScheme(SignInSchemes.Caller, displayName: null, ConfigureDevelopmentCaller)
            .AddScheme<AuthenticationSchemeOptions, DevelopmentSignInHandler>(
                SignInSchemes.Development, configureOptions: null);

    private static void AddAuthentikSignIn(this IServiceCollection services, CookieSecurity cookies)
    {
        services
            .AddAuthentication(ConfigureDefaults)
            .AddPolicyScheme(SignInSchemes.Caller, displayName: null, ConfigureCaller)
            .AddCookie(SignInSchemes.Session, options => ConfigureSession(options, cookies))
            .AddOpenIdConnect(SignInSchemes.IdentityProvider, ConfigureProtocol)
            .AddPolicyScheme(SignInSchemes.Challenge, displayName: null, ConfigureChallenge);

        services
            .AddOptions<OpenIdConnectOptions>(SignInSchemes.IdentityProvider)
            .Configure<IConfiguration>(ConfigureProvider);

        services.AddSingleton<IOptionsChangeTokenSource<OpenIdConnectOptions>>(provider =>
            new ConfigurationChangeTokenSource<OpenIdConnectOptions>(
                SignInSchemes.IdentityProvider, provider.GetRequiredService<IConfiguration>()));

        services.AddSingleton<SessionCookieEvents>();
        services.AddSingleton<IdentityProviderEvents>();
    }

    // Anonymous, so a person without the required group can sign out too
    public static WebApplication MapCrawlstoneAuthentication(this WebApplication app)
    {
        app
            .MapPost(AnonymousRoutes.SignOut, SignOutEndpoint.PostAsync)
            .AllowAnonymous();

        return app;
    }

    private static void ConfigureDefaults(AuthenticationOptions options)
    {
        options.DefaultScheme = SignInSchemes.Caller;
        options.DefaultChallengeScheme = SignInSchemes.Challenge;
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
        options.SignInScheme = SignInSchemes.Session;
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

    // Not from the monitor of `AuthentikOptions`, which may reload after these and still hold the old provider
    private static void ConfigureProvider(OpenIdConnectOptions options, IConfiguration configuration)
    {
        var settings = AuthentikOptions.From(configuration);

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
            : SignInSchemes.Session;

    // The fake admin signs every request in but one that shows a key; Policies.Api still asks for the key
    private static string DevelopmentCallerSchemeOf(HttpContext context) =>
        ApiRoutes.IsApi(context.Request) && HasKey(context.Request)
            ? AuthenticationSchemes.ApiKey
            : SignInSchemes.Development;

    // A browser asking for a page goes to Authentik, a program that shows a key there gets its 401
    private static string ChallengeSchemeOf(HttpContext context)
    {
        if (ApiRoutes.IsApi(context.Request) || HasKey(context.Request)) return AuthenticationSchemes.ApiKey;

        return PageRequests.IsPage(context.Request)
            ? SignInSchemes.IdentityProvider
            : SignInSchemes.Session;
    }

    private static bool HasKey(HttpRequest request) => ApiKeyHeaders.ReadFrom(request) is not null;
}
