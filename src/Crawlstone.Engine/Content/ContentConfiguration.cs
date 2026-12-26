using Crawlstone.Engine.Common.Options;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;

namespace Crawlstone.Engine.Content;

public static class ContentConfiguration
{
    public static IServiceCollection AddContent(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<ContentLimitsOptions>(ContentLimitsOptions.Section);
        services.AddSingleton<IContentReader, ContentReader>();

        return services;
    }
}
