namespace Crawlstone.Engine.Infrastructure.Validation;

public static class OptionsRegistration
{
    // Bound to the section and checked at the start by the `IValidator<TOptions>` registered beside it
    public static IServiceCollection AddOptionsWithFluentValidation<TOptions>(
        this IServiceCollection services, string sectionName)
        where TOptions : class
    {
        services
            .AddOptions<TOptions>()
            .BindConfiguration(sectionName)
            .ValidateFluentValidation()
            .ValidateOnStart();

        return services;
    }
}
