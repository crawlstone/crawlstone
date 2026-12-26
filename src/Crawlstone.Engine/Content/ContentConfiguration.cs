using Crawlstone.Engine.Common.Options;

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
