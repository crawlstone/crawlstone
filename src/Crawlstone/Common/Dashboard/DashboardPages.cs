using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Security.Routes;

namespace Crawlstone.Common.Dashboard;

public sealed class DashboardPages : IHostPages
{
    // A page that threw answers a document of its own, since the shell may be what failed
    public void UseErrors(IApplicationBuilder pages)
    {
        pages.UseExceptionHandler(AnonymousRoutes.Error, createScopeForErrors: true);
        pages.UseStatusCodePagesWithReExecute(PageRoutes.NotFound, createScopeForStatusCodePages: true);
    }

    public void UseAntiforgery(IApplicationBuilder app) => app.UseAntiforgery();

    public void UseDrain(IApplicationBuilder app) => app.UseMiddleware<DashboardDrain>();
}
