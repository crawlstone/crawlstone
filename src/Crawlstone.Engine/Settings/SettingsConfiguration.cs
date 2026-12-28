using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings.Changes;
using Crawlstone.Engine.Settings.Options;
using Crawlstone.Engine.Settings.Storage;
using JasperFx.Events.Projections;
using Marten;

namespace Crawlstone.Engine.Settings;

public static class SettingsConfiguration
{
    // The tag of the checks /health/ready runs
    private const string Readiness = "ready";

    // What the dashboard stores, on its way into the configuration
    public static IServiceCollection AddSettings(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<RetentionOptions>(RetentionOptions.Section);
        services.AddEditableSection<RetentionOptions>(RetentionSection.Editable);

        services.AddSingleton<SettingSecrets>();
        services.AddSingleton<StoredSettings>();
        services.AddSingleton<SettingsComposer>();
        services.AddSingleton<SettingsStorage>();
        services.AddSingleton<ISettingsEditor, SettingsEditor>();
        services.AddHostedService<SettingsWatcher>();
        services
            .AddHealthChecks()
            .AddCheck<SettingsHealthCheck>("settings", tags: [Readiness]);

        services.ConfigureMarten(options =>
            options.Projections.Add(new SettingOverridesProjection(), ProjectionLifecycle.Inline));

        return services;
    }
}
