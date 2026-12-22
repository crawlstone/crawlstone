namespace Flint.Features.Jobs.Pages;

/// <summary>What the dashboard's pages of jobs read through.</summary>
public static class JobPagesRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddJobPages()
        {
            return services;
        }
    }
}
