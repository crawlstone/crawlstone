namespace Flint.Features.Settings;

public static class SettingsRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddSettings() => services;
    }
}
