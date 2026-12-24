namespace Crawlstone.Engine.Features.Content;

public static class ContentRegistration
{
    extension(IServiceCollection services)
    {
        // Its limits are runtime settings, which AddSettings finds by itself
        public IServiceCollection AddContent() => services.AddSingleton<IContentReader, ContentReader>();
    }
}
