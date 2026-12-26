using FluentValidation;

namespace Crawlstone.Engine.Infrastructure.Settings;

public static class StoredConfigurationRegistration
{
    /// <summary>
    /// Adds the stored settings as the last source, so they win over files and the environment.
    /// </summary>
    public static WebApplicationBuilder AddStoredConfiguration(this WebApplicationBuilder builder)
    {
        var stored = new StoredConfigurationProvider();
        builder.Services.AddSingleton(stored);
        ((IConfigurationBuilder)builder.Configuration).Add(stored);

        return builder;
    }

    /// <summary>
    /// Lets the dashboard edit a section, called beside the registration of its options and their validator.
    /// Read its options through <c>IOptionsMonitor</c>, or a change waits for a restart.
    /// </summary>
    public static IServiceCollection AddEditableSection<TOptions>(
        this IServiceCollection services, EditableSection section)
        where TOptions : class, new() =>
        services
            .AddSingleton(section)
            .AddSingleton<ISectionOptions>(provider =>
                new SectionOptions<TOptions>(section, provider.GetRequiredService<IValidator<TOptions>>()));
}
