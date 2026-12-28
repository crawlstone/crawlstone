using Crawlstone.Engine.Infrastructure.Security.Authentication;

namespace Crawlstone.Engine.Activity.Log;

// Around the whole pipeline, so the record also knows what the error handling and the limits answered
internal sealed class RequestRecording(RequestLog log) : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
        app =>
        {
            app.Use((context, following) =>
                ApiRoutes.IsApi(context.Request)
                    ? log.RecordAsync(context, following)
                    : following(context));

            next(app);
        };
}
