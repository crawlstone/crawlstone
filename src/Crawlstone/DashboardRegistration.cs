using Crawlstone.Features.Playground;
using Crawlstone.Infrastructure.Authentication;
using Crawlstone.Infrastructure.Authorization;
using Crawlstone.Infrastructure.Rendering;

namespace Crawlstone;

/// <summary>The dashboard on top of the Engine: its sign-in, its pages and the playground.</summary>
public static class DashboardRegistration
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddDashboard()
        {
            builder.AddCrawlstoneAuthentication();
            builder.Services.AddSignInPolicies();
            builder.Services.AddCrawlstoneRendering();
            builder.Services.AddPlayground();

            return builder;
        }
    }

    extension(WebApplication app)
    {
        public WebApplication MapDashboard()
        {
            app.MapCrawlstoneAuthentication();
            app.MapCrawlstoneRendering();

            return app;
        }
    }
}
