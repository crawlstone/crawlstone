namespace Flint.Features.Jobs;

public static class JobsRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddJobs() => services;
    }
}
