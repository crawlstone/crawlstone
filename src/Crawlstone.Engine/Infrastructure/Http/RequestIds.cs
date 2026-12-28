using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;

namespace Crawlstone.Engine.Infrastructure.Http;

/// <summary>
/// One id per request, sent as <c>X-Request-Id</c>; the request log stores its record under it.
/// </summary>
public static class RequestIds
{
    public const string Header = "X-Request-Id";

    private static readonly object Key = new();

    extension(HttpContext context)
    {
        /// <summary>
        /// The request's id, made when first asked for.
        /// </summary>
        public Guid RequestId
        {
            get
            {
                if (context.Items[Key] is Guid known) return known;

                var id = context.RequestServices.GetRequiredService<Ids>().New();
                context.Items[Key] = id;

                return id;
            }
        }
    }

    // OnStarting, since the error handling clears the headers set before it
    public static IApplicationBuilder UseRequestIds(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() => WriteHeader(context));
            return next(context);
        });

    private static Task WriteHeader(HttpContext context)
    {
        context.Response.Headers[Header] = context.RequestId.ToString();
        return Task.CompletedTask;
    }
}
