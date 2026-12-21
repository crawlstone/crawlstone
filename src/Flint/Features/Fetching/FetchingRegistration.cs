namespace Flint.Features.Fetching;

public static class FetchingRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddFetching() => services;
    }
}
