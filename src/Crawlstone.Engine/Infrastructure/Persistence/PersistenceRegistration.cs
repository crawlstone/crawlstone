using System.Diagnostics.CodeAnalysis;
using JasperFx;
using JasperFx.Events.Daemon;
using Marten;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Wolverine.Marten;

namespace Crawlstone.Engine.Infrastructure.Persistence;

public static class PersistenceRegistration
{
    public const string ConnectionStringName = "Crawlstone";

    extension(IServiceCollection services)
    {
        // One Marten store on ConnectionStrings:Crawlstone, its schema brought up to date on every startup
        public IServiceCollection AddCrawlstonePersistence(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString(ConnectionStringName);
            CheckConnectionString(connectionString);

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

    // Npgsql's own words can quote a part of the password, so none of them is passed on
    private static void CheckConnectionString([NotNull] string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException($"ConnectionStrings:{ConnectionStringName} is not set");

        try
        {
            _ = new NpgsqlConnectionStringBuilder(connectionString);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or InvalidCastException)
        {
            throw new InvalidOperationException(
                $"ConnectionStrings:{ConnectionStringName} can't be read. It is a list such as "
                + "Host=postgres;Database=crawlstone;Username=crawlstone;Password=…, and a value with ; or = "
                + "stands in quotes. With docker compose look at POSTGRES_PASSWORD and CRAWLSTONE_COMMAND_TIMEOUT");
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
