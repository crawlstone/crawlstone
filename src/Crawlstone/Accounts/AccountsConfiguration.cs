using Crawlstone.Accounts.Endpoints;
using Crawlstone.Accounts.Options;
using Crawlstone.Accounts.SignIn;
using Crawlstone.Accounts.Storage;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Crawlstone.Security.ValueObjects;
using Marten;
using Microsoft.AspNetCore.RateLimiting;

namespace Crawlstone.Accounts;

public static class AccountsConfiguration
{
    public static IServiceCollection AddAccounts(this IServiceCollection services)
    {
        services.AddSingleton<SignInSteps>();
        services.AddSingleton<DashboardAccounts>();
        services.AddSingleton<ISessionAccounts, SessionAccounts>();
        services.AddHostedService<FirstAdmin>();
        services.AddOptionsWithFluentValidation<FirstAdminOptions>(FirstAdminOptions.Section);
        services.ConfigureMarten(options => options.Schema.For<DashboardAccount>().UseOptimisticConcurrency(true));
        services.Configure<RateLimiterOptions>(options => options.AddPolicy<string, SignInLimit>(SignInLimit.Policy));

        return services;
    }

    // Anonymous, since they are how a person gets a session
    public static WebApplication MapAccounts(this WebApplication app)
    {
        // The fake admin is always signed in, and there is no session to give anybody else
        var mode = SignInModes.ModeOf(app.Configuration, app.Environment);
        if (mode is SignInMode.Development) return app;

        var pages = app
            .MapGroup("")
            .AllowAnonymous();

        pages.MapGet(AnonymousRoutes.Setup, SetupEndpoint.GetAsync);
        pages.MapGet(AnonymousRoutes.SignIn, SignInEndpoint.GetAsync);
        pages.MapGet(AnonymousRoutes.SignInCode, SignInCodeEndpoint.GetAsync);

        var forms = app
            .MapGroup("")
            .AllowAnonymous()
            .RequireRateLimiting(SignInLimit.Policy);

        forms.MapPost(AnonymousRoutes.Setup, SetupEndpoint.PostAsync);
        forms.MapPost(AnonymousRoutes.SignIn, SignInEndpoint.PostAsync);
        forms.MapPost(AnonymousRoutes.SignInCode, SignInCodeEndpoint.PostAsync);

        return app;
    }
}
