namespace Crawlstone.Engine.Features.Content;

public static class ContentRegistration
{
    // Its limits are runtime settings, which AddSettings finds by itself
    public static IServiceCollection AddContent(this IServiceCollection services) =>
        services.AddSingleton<IContentReader, ContentReader>();
}
