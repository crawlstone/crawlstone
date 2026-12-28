using Crawlstone.Engine.Audit.Entries;
using Crawlstone.Engine.Audit.Log;
using Crawlstone.Engine.Infrastructure.Critterstack.Retention;
using Crawlstone.Engine.Settings.Options;
using JasperFx.Events.Projections;
using Marten;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Audit;

public static class AuditConfiguration
{
    public static IServiceCollection AddAudit(this IServiceCollection services)
    {
        services.AddSingleton<AuditLog>();
        services.AddSingleton<IAuditReader>(provider => provider.GetRequiredService<AuditLog>());
        services.AddAuditSource<SettingsAuditSource>();
        services.ConfigureMarten(Configure);
        services.AddRetention<AuditEntry>(entry => entry.At, RetentionOf);

        return services;
    }

    /// <summary>
    /// Registers the events of a feature that the audit log tells.
    /// </summary>
    public static IServiceCollection AddAuditSource<TSource>(this IServiceCollection services)
        where TSource : class, IAuditSource =>
        services.AddSingleton<IAuditSource, TSource>();

    private static TimeSpan? RetentionOf(IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptionsMonitor<RetentionOptions>>();

        return options.CurrentValue.AuditDays is > 0 and var days
            ? TimeSpan.FromDays(days)
            : null;
    }

    private static void Configure(IServiceProvider services, StoreOptions options)
    {
        var projection = new AuditProjection(services.GetServices<IAuditSource>());

        options.Projections.Add(projection, ProjectionLifecycle.Inline);
        options.Events.AddEventTypes(projection.IncludedEventTypes);
        options.Schema.For<AuditEntry>().Duplicate(entry => entry.At);
    }
}
