namespace Crawlstone.Engine.Infrastructure.Errors;

public static class ErrorConfiguration
{
    public static IServiceCollection AddCrawlstoneErrors(this IServiceCollection services)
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
