using Crawlstone.Engine.Infrastructure.Validation;
using FluentValidation;
using JasperFx.Events.Projections;
using Marten;

namespace Crawlstone.Engine.Features.Settings;

public static class SettingsRegistration
{
    // The tag of the checks /health/ready runs
    private const string Readiness = "ready";

    // What the dashboard stores, on its way into the configuration
    public static IServiceCollection AddSettings(this IServiceCollection services)
    {
        services.AddSingleton<IValidator<RetentionOptions>, RetentionOptionsValidator>();
        services.AddOptionsWithFluentValidation<RetentionOptions>(RetentionOptions.Section);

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
