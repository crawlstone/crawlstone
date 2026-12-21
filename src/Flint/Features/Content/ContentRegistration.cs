namespace Flint.Features.Content;

public static class ContentRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddContent() => services;
    }
}
