using Crawlstone.Engine.Infrastructure.Validation;
using FluentValidation;

namespace Crawlstone.Engine.Features.Content;

public static class ContentRegistration
{
    public static IServiceCollection AddContent(this IServiceCollection services)
    {
        services.AddSingleton<IValidator<ContentLimitsOptions>, ContentLimitsOptionsValidator>();
        services.AddOptionsWithFluentValidation<ContentLimitsOptions>(ContentLimitsOptions.Section);
        services.AddSingleton<IContentReader, ContentReader>();

        return services;
    }
}
