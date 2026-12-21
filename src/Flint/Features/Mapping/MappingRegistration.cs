namespace Flint.Features.Mapping;

public static class MappingRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddMapping() => services;
    }
}
