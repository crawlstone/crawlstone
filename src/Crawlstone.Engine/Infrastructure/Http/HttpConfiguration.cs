using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Json;
using Wolverine.Http;

namespace Crawlstone.Engine.Infrastructure.Http;

public static class HttpConfiguration
{
    /// <summary>
    /// Adds Wolverine.HTTP endpoints, with problem+json for every API error.
    /// </summary>
    public static IServiceCollection AddCrawlstoneHttp(this IServiceCollection services)
    {
        services.AddWolverineHttp();
        services.AddCrawlstoneErrors();
        services.ConfigureHttpJsonOptions(options => CrawlstoneJson.Configure(options.SerializerOptions));
        services.AddCrawlstoneForwardedHeaders();
        services.AddCrawlstoneOpenApi();
        services.AddCors();

        return services;
    }

    public static WebApplication UseCrawlstoneHttp(this WebApplication app, IHostPages? pages)
    {
        // Before all that reads the scheme or the caller's address: redirect URIs, Secure cookies, antiforgery
        app.UseForwardedHeaders();
        app.UseMiddleware<UnknownProxyHint>();
        app.UseRequestIds();

        app.UseErrors(pages);

        // Ahead of the authorization, since a browser asks first and without the key
        app.UseCompatClients();

        // After the error handling, so the document it re-executes for is routed again
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();

        // Behind the authorization, so a request without a valid key costs nobody's limit and gets no bucket
        app.UseRateLimiter();
        app.UseMiddleware<JsonBodyMiddleware>();
        pages?.UseAntiforgery(app);
        app.MapWolverineEndpoints(Configure);
        app.MapCrawlstoneOpenApi();
        // Without a policy, so who has no business on the API is told what it says on any route that is not there
        app.MapUnknownRoutes("api");

        return app;
    }

    private static void UseErrors(this WebApplication app, IHostPages? pages)
    {
        if (pages is null)
        {
            UseApiErrors(app);
            return;
        }

        app.UseWhen(context => PageRequests.IsPage(context.Request), pages.UseErrors);
        app.UseWhen(context => !PageRequests.IsPage(context.Request), UseApiErrors);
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
