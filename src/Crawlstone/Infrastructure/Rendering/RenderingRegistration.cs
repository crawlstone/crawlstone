using Crawlstone.Components;
using Crawlstone.Components.Documents;
using Crawlstone.Components.Secrets;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Infrastructure.Authorization;
using Crawlstone.Ui;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Crawlstone.Infrastructure.Rendering;

public static class RenderingRegistration
{
    // Longer than Blazor keeps the circuit of a closed tab: a call that fails before it is gone counts as a crash
    private static readonly TimeSpan LongestCall = TimeSpan.FromMinutes(5);

    // It names the address, and with it the page or the words somebody asked for; the circuit logs the failure too
    private const string NavigationLog = "Microsoft.AspNetCore.Components.Server.Circuits.RemoteNavigationManager";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddCrawlstoneRendering()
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
            services.AddSecrets();

            return services;
        }
    }

    extension(WebApplication app)
    {
        public WebApplication MapCrawlstoneRendering()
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
        private void MapDocument<TDocument>(string route, int statusCode) where TDocument : IComponent =>
            app
                .MapGet(route, () => new RazorComponentResult<TDocument> { StatusCode = statusCode })
                .AllowAnonymous();
    }
}
