namespace Flint.Features.Searching;

public static class SearchingRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddSearching() => services;
    }
}
