namespace Flint.Features.Activity;

public static class ActivityRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddActivity() => services;
    }
}
