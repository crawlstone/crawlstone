using Crawlstone.Engine.Infrastructure.Persistence;

namespace Crawlstone.Engine.Infrastructure.Http;

/// <summary>One id per request, sent as `X-Request-Id`; the request log stores its record under it.</summary>
public static class RequestIds
{
    public const string Header = "X-Request-Id";

    private static readonly object Key = new();

    extension(HttpContext context)
    {
        // Made on first use, so whoever asks first decides it for the whole request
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

    extension(IApplicationBuilder app)
    {
        // OnStarting, since the error handling clears the headers set before it
        public IApplicationBuilder UseRequestIds() =>
            app.Use((context, next) =>
            {
                context.Response.OnStarting(() => WriteHeader(context));
                return next(context);
            });
    }

    private static Task WriteHeader(HttpContext context)
    {
        context.Response.Headers[Header] = context.RequestId.ToString();
        return Task.CompletedTask;
    }
}
