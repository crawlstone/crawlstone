using System.Linq.Expressions;
using Marten;

namespace Crawlstone.Engine.Infrastructure.Critterstack.Retention;

public static class RetentionConfiguration
{
    public static IServiceCollection AddCrawlstoneRetention(this IServiceCollection services)
    {
        services.AddSingleton<RetentionSweep>();
        services.AddHostedService(provider => provider.GetRequiredService<RetentionSweep>());

        return services;
    }

    /// <summary>
    /// Has the sweep delete documents once the moment they name has passed.
    /// Index that moment, and read no document past it.
    /// </summary>
    public static IServiceCollection AddRetention<TDocument>(
        this IServiceCollection services, Expression<Func<TDocument, DateTimeOffset>> expiresAt)
        where TDocument : notnull =>
        services.AddRetention(expiresAt, _ => TimeSpan.Zero);

    /// <summary>
    /// Has the sweep delete documents a while after a moment of theirs.
    /// The lifetime is asked for each time, <c>null</c> keeps them for good.
    /// </summary>
    public static IServiceCollection AddRetention<TDocument>(
        this IServiceCollection services,
        Expression<Func<TDocument, DateTimeOffset>> moment,
        Func<IServiceProvider, TimeSpan?> lifetime)
        where TDocument : notnull =>
        services.AddSingleton<IRetention>(provider => new DocumentRetention<TDocument>(
            provider.GetRequiredService<IDocumentStore>(),
            provider.GetRequiredService<TimeProvider>(),
            moment,
            () => lifetime(provider)));
}
