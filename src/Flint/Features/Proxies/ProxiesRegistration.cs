namespace Flint.Features.Proxies;

public static class ProxiesRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddProxies() => services;
    }
}
