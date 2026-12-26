using Crawlstone.Common.Secrets;
using Crawlstone.Components;
using Crawlstone.Components.Pages;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Security.Routes;
using Crawlstone.Security.SignIn;
using Crawlstone.Ui;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Crawlstone.Common.Dashboard;

public static class DashboardConfiguration
{
    // Longer than Blazor keeps the circuit of a closed tab: a call that fails before it is gone counts as a crash
    private static readonly TimeSpan LongestCall = TimeSpan.FromMinutes(5);

    // It names the address, and with it the page or the words somebody asked for; the circuit logs the failure too
    private const string NavigationLog = "Microsoft.AspNetCore.Components.Server.Circuits.RemoteNavigationManager";

    public static IServiceCollection AddDashboard(this IServiceCollection services)
    {
        services
            .AddRazorComponents()
            .AddInteractiveServerComponents(circuits =>
            {
                circuits.JSInteropDefaultCallTimeout = LongestCall;

                // Else a tab away for longer comes back as a new page, without the secret that was on screen
                circuits.PersistedCircuitInMemoryMaxRetained = 0;
            });

        services.AddLogging(logs => logs.AddFilter(NavigationLog, LogLevel.None));

        services.AddCascadingAuthenticationState();
        services.AddSingleton<IHostPages, DashboardPages>();
        services.AddUi();
        services.AddValidatorsFromAssemblyContaining<Program>(ServiceLifetime.Singleton, includeInternalTypes: true);
        services.AddSecrets();

        return services;
    }

    public static WebApplication MapDashboard(this WebApplication app)
    {
        // Styles, scripts and the logo only, which the documents without a session need too
        app
            .MapStaticAssets()
            .AllowAnonymous();

        app.MapDocument<AccessDeniedDocument>(AnonymousRoutes.AccessDenied, StatusCodes.Status403Forbidden);
        app.MapDocument<SignInFailedDocument>(AnonymousRoutes.SignInFailed, StatusCodes.Status401Unauthorized);
        app.MapDocument<ErrorDocument>(AnonymousRoutes.Error, StatusCodes.Status500InternalServerError);

        app
            .MapRazorComponents<App>()
            .AddInteractiveServerRenderMode()
            .RequireAuthorization(SignInPolicies.Dashboard);

        return app;
    }

    // A page rendered once, without the shell and without a circuit
    private static void MapDocument<TDocument>(this WebApplication app, string route, int statusCode)
        where TDocument : IComponent =>
        app
            .MapGet(route, () => new RazorComponentResult<TDocument> { StatusCode = statusCode })
            .AllowAnonymous();
}
