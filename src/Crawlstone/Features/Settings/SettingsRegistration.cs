using Crawlstone.Features.Settings.Pages;
using Crawlstone.Infrastructure.Settings;
using JasperFx.Events.Projections;
using Marten;

namespace Crawlstone.Features.Settings;

public static class SettingsRegistration
{
    // The tag of the checks /health/ready runs
    private const string Readiness = "ready";

    extension(IServiceCollection services)
    {
        // The [RuntimeSettings] classes of every feature, with the dashboard's overrides over them
        public IServiceCollection AddSettings()
        {
            services.AddRuntimeSettings(typeof(SettingsRegistration).Assembly);
            services.AddSingleton<SettingSecrets>();
            services.AddSingleton<StoredSettings>();
            services.AddSingleton<SettingDecisions>();
            services.AddSingleton<SettingsStorage>();
            services.AddSingleton<RuntimeSettings>();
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
}
