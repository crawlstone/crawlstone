using Crawlstone.Engine.Infrastructure.Validation;

namespace Crawlstone.Engine.Features.Content;

public static class ContentRegistration
{
    public static IServiceCollection AddContent(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<ContentLimitsOptions>(ContentLimitsOptions.Section);
        services.AddSingleton<IContentReader, ContentReader>();

        return services;
    }
}
