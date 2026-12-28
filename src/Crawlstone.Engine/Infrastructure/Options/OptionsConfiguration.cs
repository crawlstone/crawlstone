namespace Crawlstone.Engine.Infrastructure.Options;

public static class OptionsConfiguration
{
    /// <summary>
    /// Binds options to the section and checks them at start with the registered <c>IValidator</c>.
    /// </summary>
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
