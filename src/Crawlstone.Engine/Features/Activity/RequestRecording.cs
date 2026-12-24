using Crawlstone.Engine.Infrastructure.Authentication;

namespace Crawlstone.Engine.Features.Activity;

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
