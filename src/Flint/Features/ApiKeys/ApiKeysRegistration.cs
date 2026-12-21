namespace Flint.Features.ApiKeys;

public static class ApiKeysRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddApiKeys() => services;
    }
}
