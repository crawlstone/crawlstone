using Flint.Components;
using Flint.Components.Documents;
using Flint.Components.Ui;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Flint.Infrastructure.Rendering;

public static class RenderingRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddFlintRendering()
        {
            services
                .AddRazorComponents()
                .AddInteractiveServerComponents();

            services.AddCascadingAuthenticationState();
            services.AddUi();

            return services;
        }
    }

    extension(WebApplication app)
    {
        public WebApplication MapFlintRendering()
        {
            // Styles and scripts only, which the documents without a session need too
            app
                .MapStaticAssets()
                .AllowAnonymous();

            app.MapDocument<AccessDeniedDocument>(AnonymousRoutes.AccessDenied, StatusCodes.Status403Forbidden);
            app.MapDocument<SignInFailedDocument>(AnonymousRoutes.SignInFailed, StatusCodes.Status401Unauthorized);
            app.MapDocument<ErrorDocument>(AnonymousRoutes.Error, StatusCodes.Status500InternalServerError);

            app
                .MapRazorComponents<App>()
                .AddInteractiveServerRenderMode()
                .RequireAuthorization(Policies.Dashboard);

            return app;
        }

        // A page rendered once, without the shell and without a circuit
        private void MapDocument<TDocument>(string route, int statusCode) where TDocument : IComponent =>
            app
                .MapGet(route, () => new RazorComponentResult<TDocument> { StatusCode = statusCode })
                .AllowAnonymous();
    }
}
