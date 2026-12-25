using FluentValidation;

namespace Crawlstone.Engine.Infrastructure.Settings;

public static class StoredConfigurationRegistration
{
    // Added last, so what the dashboard stored wins over the files and the environment
    public static WebApplicationBuilder AddStoredConfiguration(this WebApplicationBuilder builder)
    {
        var stored = new StoredConfigurationProvider();
        builder.Services.AddSingleton(stored);
        ((IConfigurationBuilder)builder.Configuration).Add(stored);

        return builder;
    }

    // Beside the options' own registration; read them through `IOptionsMonitor`, or a change waits for a restart
    public static IServiceCollection AddEditableSection<TOptions>(
        this IServiceCollection services, EditableSection section)
        where TOptions : class, new() =>
        services
            .AddSingleton(section)
            .AddSingleton<ISectionOptions>(provider =>
                new SectionOptions<TOptions>(section, provider.GetRequiredService<IValidator<TOptions>>()));
}
