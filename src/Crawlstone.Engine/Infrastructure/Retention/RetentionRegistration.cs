using System.Linq.Expressions;
using Marten;

namespace Crawlstone.Engine.Infrastructure.Retention;

public static class RetentionRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddCrawlstoneRetention()
        {
            services.AddSingleton<RetentionSweep>();
            services.AddHostedService(provider => provider.GetRequiredService<RetentionSweep>());

            return services;
        }

        /// <summary>
        /// Has the sweep delete documents once the moment they name has passed. Index it, and read none past it.
        /// </summary>
        public IServiceCollection AddRetention<TDocument>(Expression<Func<TDocument, DateTimeOffset>> expiresAt)
            where TDocument : notnull =>
            services.AddRetention(expiresAt, _ => TimeSpan.Zero);

        /// <summary>
        /// Has the sweep delete documents a while after a moment of theirs. The lifetime is asked for each time; null
        /// keeps them for good.
        /// </summary>
        public IServiceCollection AddRetention<TDocument>(
            Expression<Func<TDocument, DateTimeOffset>> moment, Func<IServiceProvider, TimeSpan?> lifetime)
            where TDocument : notnull =>
            services.AddSingleton<IRetention>(provider => new DocumentRetention<TDocument>(
                provider.GetRequiredService<IDocumentStore>(),
                provider.GetRequiredService<TimeProvider>(),
                moment,
                () => lifetime(provider)));
    }
}
