using System.Security.Cryptography;
using System.Text;
using JasperFx;
using Npgsql;
using Wolverine;

namespace Crawlstone.Engine.Infrastructure.Critterstack.Nodes;

public static class MessagingConfiguration
{
    // Longer than an outage lasts, as a node can't say meanwhile which messages it still has
    private static readonly TimeSpan LongestUntaken = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Adds Wolverine on Marten's database: transactions, durable local queues and the outbox.
    /// </summary>
    public static WebApplicationBuilder AddCrawlstoneMessaging(
        this WebApplicationBuilder builder, TimeSpan drainTimeout)
    {
        builder.Services.AddSingleton(CreateNodeFiles);

        // There an open file can't be renamed, and nobody runs Crawlstone for long
        if (!OperatingSystem.IsWindows()) builder.Services.AddHostedService<DeadNodes>();

        builder.Host.UseWolverine(options => Configure(options, drainTimeout));
        return builder;
    }

    // A folder per database, since other Crawlstones on this machine may work on another one
    private static NodeFiles CreateNodeFiles(IServiceProvider services)
    {
        var database = services.GetRequiredService<NpgsqlDataSource>();
        var target = new NpgsqlConnectionStringBuilder(database.ConnectionString);
        var name = Encoding.UTF8.GetBytes($"{target.Host}:{target.Port}/{target.Database}");
        var hash = Convert.ToHexStringLower(SHA256.HashData(name));

        return new NodeFiles(Path.Combine(Path.GetTempPath(), "crawlstone-nodes", hash[..16]), TimeProvider.System);
    }

    private static void Configure(WolverineOptions options, TimeSpan drainTimeout)
    {
        // The entry assembly of a test run is the test project, so name the one with the handlers
        options.ApplicationAssembly = typeof(MessagingConfiguration).Assembly;
        // Wolverine takes the assembly's name by default, and its meter is named after this
        options.ServiceName = "Crawlstone";
        options.Durability.DrainTimeout = drainTimeout;
        // A commit whose answer got lost leaves messages this node owns and doesn't know, else until its next start
        options.Durability.InboxStaleTime = LongestUntaken;
        // A trace every few seconds that says nothing but that this node is alive
        options.Durability.NodeAssignmentHealthCheckTracingEnabled = false;
        options.AutoBuildMessageStorageOnStartup = AutoCreate.CreateOrUpdate;

        options.Policies.AutoApplyTransactions();
        options.Policies.UseDurableLocalQueues();
        options.Policies.UseDurableOutboxOnAllSendingEndpoints();
        options.EnableRelayOfUserName = true;

        // Its message can name the page a handler worked on, and the log has it anyway
        options.Tracking.RecordExceptionsOnSpans = false;

        // A Fault<T> goes out only where something routes it, so this costs nothing until a handler wants one
        options.PublishFaultEvents();
    }
}
