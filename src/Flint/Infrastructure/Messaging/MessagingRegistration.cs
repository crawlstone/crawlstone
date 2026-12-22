using JasperFx;
using Npgsql;
using Wolverine;

namespace Flint.Infrastructure.Messaging;

public static class MessagingRegistration
{
    extension(WebApplicationBuilder builder)
    {
        // Wolverine on Marten's database: transactions, durable local queues and the outbox
        public WebApplicationBuilder AddFlintMessaging(TimeSpan drainTimeout)
        {
            builder.Services.AddSingleton(CreateNodeFiles);

            // There an open file can't be renamed, and nobody runs Flint for long
            if (!OperatingSystem.IsWindows()) builder.Services.AddHostedService<DeadNodes>();

            builder.Host.UseWolverine(options => Configure(options, drainTimeout));
            return builder;
        }
    }

    private static NodeFiles CreateNodeFiles(IServiceProvider services)
    {
        var database = services.GetRequiredService<NpgsqlDataSource>();
        return NodeFiles.For(database, TimeProvider.System);
    }

    private static void Configure(WolverineOptions options, TimeSpan drainTimeout)
    {
        // The entry assembly of a test run is the test project, so name the one with the handlers
        options.ApplicationAssembly = typeof(MessagingRegistration).Assembly;
        options.Durability.DrainTimeout = drainTimeout;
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
