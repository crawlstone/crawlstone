using JasperFx;
using JasperFx.Events.Daemon;
using Marten;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Wolverine.Marten;

namespace Flint.Infrastructure.Persistence;

public static class PersistenceRegistration
{
    public const string ConnectionStringName = "Flint";

    extension(IServiceCollection services)
    {
        // One Marten store on ConnectionStrings:Flint, its schema brought up to date on startup in every environment
        public IServiceCollection AddFlintPersistence(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString(ConnectionStringName);
            if (string.IsNullOrEmpty(connectionString))
                throw new InvalidOperationException($"ConnectionStrings:{ConnectionStringName} is not set");

            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<Ids>();
            services.AddSingleton<IConfigureMarten, RedactedMartenLogging>();
            services.AddSingleton<IConfigureMarten, EventClock>();
            services.AddSingleton(provider => CreateDataSource(connectionString, provider));

            services
                .AddMarten(ConfigureStore)
                .UseNpgsqlDataSource()
                .UseLightweightSessions()
                .AddAsyncDaemon(DaemonMode.Solo)
                .IntegrateWithWolverine()
                .ApplyAllDatabaseChangesOnStartup();

            // Marten puts its own start first, which does the same with the time limit of a query
            services.Insert(0, ServiceDescriptor.Singleton<IHostedService, SchemaUpdate>());

            return services;
        }
    }

    // Through the host's loggers, so Npgsql's logs go where the app's go
    private static NpgsqlDataSource CreateDataSource(string connectionString, IServiceProvider services)
    {
        var builder = new NpgsqlDataSourceBuilder(connectionString);
        builder.UseLoggerFactory(services.GetRequiredService<ILoggerFactory>());

        return builder.Build();
    }

    // Features add their projections and indexes through ConfigureMarten, which Marten applies after this
    private static void ConfigureStore(StoreOptions options)
    {
        options.AutoCreateSchemaObjects = AutoCreate.CreateOrUpdate;

        // Who changed what and why, on every event, for the audit log
        options.Events.MetadataConfig.CorrelationIdEnabled = true;
        options.Events.MetadataConfig.CausationIdEnabled = true;
        options.Events.MetadataConfig.HeadersEnabled = true;
        options.Events.MetadataConfig.UserNameEnabled = true;
    }
}
