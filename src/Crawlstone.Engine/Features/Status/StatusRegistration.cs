namespace Crawlstone.Engine.Features.Status;

public static class StatusRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddStatus() => services.AddSingleton<AppVersion>();
    }
}
