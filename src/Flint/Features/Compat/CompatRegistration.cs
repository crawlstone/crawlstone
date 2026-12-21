namespace Flint.Features.Compat;

public static class CompatRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddCompat() => services;
    }

    extension(WebApplication app)
    {
        // The facade's minimal API routes, which Wolverine does not discover
        public WebApplication MapCompat() => app;
    }
}
