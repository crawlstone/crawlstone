namespace Flint.Infrastructure.Live;

public static class LiveRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddFlintLiveFeed() => services.AddSingleton<ILiveFeed, LiveFeed>();
    }
}
