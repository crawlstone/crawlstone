using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Net.Http.Headers;

namespace Crawlstone.Engine.Infrastructure.Http;

// What only `/v2` allows, as Firecrawl does: a call from any website, and `HEAD` wherever it takes `GET`
internal static class CompatClients
{
    private static readonly TimeSpan PreflightAge = TimeSpan.FromHours(1);

    public static void UseCompatClients(this IApplicationBuilder app) =>
        app.UseWhen(
            context => context.Request.Path.StartsWithSegments(ApiRoutes.Compat),
            compat =>
            {
                compat.UseCors(AllowEveryWebsite);
                compat.Use(AnswerHead);
            });

    // Safe, since only a key in a header counts here, and a browser adds none by itself
    private static void AllowEveryWebsite(CorsPolicyBuilder policy) =>
        policy
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader()
            .WithExposedHeaders(HeaderNames.RetryAfter, RequestIds.Header)
            .SetPreflightMaxAge(PreflightAge);

    private static Task AnswerHead(HttpContext context, RequestDelegate next)
    {
        if (HttpMethods.IsHead(context.Request.Method))
        {
            context.Request.Method = HttpMethods.Get;
            context.Response.Body = Stream.Null;
        }

        return next(context);
    }
}
