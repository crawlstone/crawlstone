using Crawlstone.Infrastructure.Authorization;
using Crawlstone.Infrastructure.Errors;
using Crawlstone.Infrastructure.Json;
using Crawlstone.Infrastructure.Rendering;
using Wolverine.Http;

namespace Crawlstone.Infrastructure.Http;

public static class HttpRegistration
{
    extension(IServiceCollection services)
    {
        // Wolverine.HTTP endpoints, problem+json for every API error
        public IServiceCollection AddCrawlstoneHttp(IConfiguration configuration)
        {
            services.AddWolverineHttp();
            services.AddCrawlstoneErrors();
            services.ConfigureHttpJsonOptions(options => CrawlstoneJson.Configure(options.SerializerOptions));
            services.AddCrawlstoneForwardedHeaders(configuration);
            services.AddCrawlstoneOpenApi();

            return services;
        }
    }

    extension(WebApplication app)
    {
        public WebApplication UseCrawlstoneHttp()
        {
            // Before all that reads the scheme or the caller's address: redirect URIs, Secure cookies, antiforgery
            app.UseForwardedHeaders();
            app.UseRequestIds();

            app.UseWhen(context => PageRequests.IsPage(context.Request), UsePageErrors);
            app.UseWhen(context => !PageRequests.IsPage(context.Request), UseApiErrors);

            // After the error handling, so the document it re-executes for is routed again
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            // Behind the authorization, so a request without a valid key costs nobody's limit and gets no bucket
            app.UseRateLimiter();
            app.UseMiddleware<JsonBodyMiddleware>();
            app.UseAntiforgery();
            app.MapWolverineEndpoints(Configure);
            app.MapCrawlstoneOpenApi();
            // Without a policy, so who has no business on the API is told what it says on any route that is not there
            app.MapUnknownRoutes("api");

            return app;
        }
    }

    // A page that threw answers a document of its own, since the shell may be what failed
    private static void UsePageErrors(IApplicationBuilder pages)
    {
        pages.UseExceptionHandler(AnonymousRoutes.Error, createScopeForErrors: true);
        pages.UseStatusCodePagesWithReExecute(PageRoutes.NotFound, createScopeForStatusCodePages: true);
    }

    // An error answered without a body, such as the session's 401, still gets its problem+json
    private static void UseApiErrors(IApplicationBuilder api)
    {
        api.UseExceptionHandler();
        api.UseStatusCodePages();
    }

    // `?limit=ten` answers 400 instead of running as if no limit were sent
    private static void Configure(WolverineHttpOptions options) => options.RejectUnparseableQueryValues = true;
}
