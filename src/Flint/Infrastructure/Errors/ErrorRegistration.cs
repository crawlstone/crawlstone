namespace Flint.Infrastructure.Errors;

public static class ErrorRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddFlintErrors()
        {
            services.AddProblemDetails(options => options.CustomizeProblemDetails = Problems.Complete);
            services.AddExceptionHandler<FlintExceptionHandler>();

            return services;
        }
    }
}
