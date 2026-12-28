using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Content;

public static class ContentConfiguration
{
    public static IServiceCollection AddContent(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<ContentLimitsOptions>(ContentLimitsOptions.Section);
        services.AddEditableSection<ContentLimitsOptions>(ContentLimitsSection.Editable);
        services.AddSingleton<IContentReader, ContentReader>();

        return services;
    }
}
