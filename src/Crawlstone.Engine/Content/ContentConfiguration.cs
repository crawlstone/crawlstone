using Crawlstone.Engine.Common.Options;
using Crawlstone.Engine.Common.Settings;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;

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
