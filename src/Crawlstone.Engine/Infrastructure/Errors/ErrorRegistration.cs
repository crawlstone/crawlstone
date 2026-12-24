namespace Crawlstone.Engine.Infrastructure.Errors;

public static class ErrorRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddCrawlstoneErrors()
        {
            // Ahead of the framework's writer, which would take every request that accepts JSON
            services.AddSingleton<IProblemDetailsWriter, CompatProblemWriter>();

            services.AddProblemDetails(options => options.CustomizeProblemDetails = Problems.Complete);
            services.AddExceptionHandler<CrawlstoneExceptionHandler>();

            // Behind the framework's writer, which is asked first
            services.AddSingleton<IProblemDetailsWriter, AnyAcceptProblemWriter>();

            return services;
        }
    }
}
