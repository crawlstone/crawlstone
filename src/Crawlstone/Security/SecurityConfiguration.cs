using System.Security.Claims;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Infrastructure.Validation;
using Crawlstone.Security.Accounts;
using Crawlstone.Security.Endpoints;
using Crawlstone.Security.Handlers;
using Crawlstone.Security.Options;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Crawlstone.Security.ValueObjects;
using FluentValidation;
using Marten;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Crawlstone.Security;

public static class SecurityConfiguration
{
    // A sign-in alone reads the groups, so nobody keeps the dashboard longer than this after losing the group
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(12);

    private static readonly TimeSpan PendingLifetime = TimeSpan.FromMinutes(10);

    public static WebApplicationBuilder AddSecurity(this WebApplicationBuilder builder)
    {
        builder.AddSignIn();
        builder.Services.AddAccounts();
        builder.Services.AddSignInPolicies();
        return builder;
    }

    // After every Configure, so the key alone stays the default of no host that has a sign-in
    public static IServiceCollection AddSignInPolicies(this IServiceCollection services)
    {
        services
            .AddOptions<AuthorizationOptions>()
            .PostConfigure<IOptionsMonitor<IdentityProviderOptions>>(ConfigurePolicies);

        return services;
    }

    private static void AddAccounts(this IServiceCollection services)
    {
        services.AddSingleton<SignInSteps>();
        services.AddSingleton<DashboardAccounts>();
        services.ConfigureMarten(options => options.Schema.For<DashboardAccount>().UseOptimisticConcurrency(true));
        services.Configure<RateLimiterOptions>(options => options.AddPolicy<string, SignInLimit>(SignInLimit.Policy));
    }

    // The local admin and the provider's code flow with a session cookie, or the fake admin where SignInModes allows it
    private static void AddSignIn(this WebApplicationBuilder builder)
    {
        var cookies = CookieSecurity.For(builder.Environment);
        var mode = SignInModes.ModeOf(builder.Configuration, builder.Environment);

        builder.Services.AddAntiforgery(options =>
            cookies.Apply(options.Cookie, "crawlstone-antiforgery", SameSiteMode.Strict));

        if (mode is SignInMode.Development)
        {
            // Unchecked: the fake admin needs no provider, only the group
            builder.Services
                .AddOptions<IdentityProviderOptions>()
                .BindConfiguration(IdentityProviderOptions.Section);

            builder.Services.AddDevelopmentSignIn();
            return;
        }

        builder.Services.AddSingleton<IValidator<IdentityProviderOptions>, IdentityProviderOptionsValidator>();
        builder.Services.AddOptionsWithFluentValidation<IdentityProviderOptions>(IdentityProviderOptions.Section);
        builder.Services.AddEditableSection<IdentityProviderOptions>(
            IdentityProviderSettings.SectionFor(builder.Configuration));

        builder.Services.AddProviderSignIn(cookies);
    }

    private static void AddDevelopmentSignIn(this IServiceCollection services) =>
        services
            .AddAuthentication(SignInSchemes.Caller)
            .AddPolicyScheme(SignInSchemes.Caller, displayName: null, ConfigureDevelopmentCaller)
            .AddScheme<AuthenticationSchemeOptions, DevelopmentSignInHandler>(
                SignInSchemes.Development, configureOptions: null);

    private static void AddProviderSignIn(this IServiceCollection services, CookieSecurity cookies)
    {
        services
            .AddAuthentication(ConfigureDefaults)
            .AddPolicyScheme(SignInSchemes.Caller, displayName: null, ConfigureCaller)
            .AddCookie(SignInSchemes.Session, options => ConfigureSession(options, cookies))
            .AddCookie(SignInSchemes.Pending, options => ConfigurePending(options, cookies))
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
    public static WebApplication MapSecurity(this WebApplication app)
    {
        app
            .MapPost(AnonymousRoutes.SignOut, SignOutEndpoint.PostAsync)
            .AllowAnonymous();

        // The fake admin is always signed in, and there is no session to give anybody else
        var mode = SignInModes.ModeOf(app.Configuration, app.Environment);
        if (mode is not SignInMode.Development) app.MapSignIn();

        return app;
    }

    // Anonymous, since they are how a person gets a session
    private static void MapSignIn(this WebApplication app)
    {
        var pages = app
            .MapGroup("")
            .AllowAnonymous();

        pages.MapGet(AnonymousRoutes.Setup, SetupEndpoint.GetAsync);
        pages.MapGet(AnonymousRoutes.SignIn, SignInEndpoint.GetAsync);
        pages.MapGet(AnonymousRoutes.SignInCode, SignInCodeEndpoint.GetAsync);
        pages.MapGet(AnonymousRoutes.SignInProvider, SignInProviderEndpoint.Get);

        var forms = app
            .MapGroup("")
            .AllowAnonymous()
            .RequireRateLimiting(SignInLimit.Policy);

        forms.MapPost(AnonymousRoutes.Setup, SetupEndpoint.PostAsync);
        forms.MapPost(AnonymousRoutes.SignIn, SignInEndpoint.PostAsync);
        forms.MapPost(AnonymousRoutes.SignInCode, SignInCodeEndpoint.PostAsync);
    }

    private static void ConfigurePolicies(
        AuthorizationOptions options, IOptionsMonitor<IdentityProviderOptions> provider)
    {
        var dashboard = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(context => IsMember(context.User))
            .Build();

        // Closed by default: the path decided whether a key or a session is read, so either will do
        var either = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(context => context.User.Key is not null || IsMember(context.User))
            .Build();

        options.AddPolicy(SignInPolicies.Dashboard, dashboard);
        options.DefaultPolicy = either;
        options.FallbackPolicy = either;

        // Asked anew each time, since the dashboard can change the group and its claim
        bool IsMember(ClaimsPrincipal user) =>
            user.IsLocalAdmin
            || user.HasClaim(provider.CurrentValue.GroupsClaim, provider.CurrentValue.RequiredGroup);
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

    private static void ConfigurePending(CookieAuthenticationOptions options, CookieSecurity cookies)
    {
        cookies.Apply(options.Cookie, "crawlstone-pending", SameSiteMode.Lax);
        options.SlidingExpiration = false;
        options.ExpireTimeSpan = PendingLifetime;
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

    // Not from the monitor of `IdentityProviderOptions`, which may reload after these and still hold the old provider
    private static void ConfigureProvider(OpenIdConnectOptions options, IConfiguration configuration)
    {
        var settings = IdentityProviderOptions.From(configuration);

        // The handler looks at every request and refuses to be made without these two
        options.Authority = settings.HasProvider ? settings.Authority : "https://provider.invalid";
        options.ClientId = settings.HasProvider ? settings.ClientId : "none";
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

    // A browser asking for a page goes to the sign-in, a program that shows a key there gets its 401
    private static string ChallengeSchemeOf(HttpContext context) =>
        ApiRoutes.IsApi(context.Request) || HasKey(context.Request)
            ? AuthenticationSchemes.ApiKey
            : SignInSchemes.Session;

    private static bool HasKey(HttpRequest request) => ApiKeyHeaders.ReadFrom(request) is not null;
}
