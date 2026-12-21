using JasperFx.Events.Projections;
using Marten;

namespace Flint.Features.Audit;

public static class AuditRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAudit()
        {
            services.AddSingleton<AuditLog>();
            services.AddAuditSource<SettingsAuditSource>();
            services.ConfigureMarten(Configure);

            return services;
        }

        // For a feature above this one: its events, whose changes the audit log tells
        public IServiceCollection AddAuditSource<TSource>() where TSource : class, IAuditSource =>
            services.AddSingleton<IAuditSource, TSource>();
    }

    private static void Configure(IServiceProvider services, StoreOptions options)
    {
        var projection = new AuditProjection(services.GetServices<IAuditSource>());

        options.Projections.Add(projection, ProjectionLifecycle.Inline);
        options.Events.AddEventTypes(projection.IncludedEventTypes);
        options.Schema.For<AuditEntry>().Duplicate(entry => entry.At);
    }
}
