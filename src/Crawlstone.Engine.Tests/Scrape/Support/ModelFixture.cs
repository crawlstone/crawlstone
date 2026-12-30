using System.Collections.Concurrent;
using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Extraction.Models;
using Crawlstone.Engine.Fetch.Addresses;
using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Engine.Infrastructure.Telemetry;
using Crawlstone.Engine.Tests.Extraction.Support;
using Crawlstone.Engine.Tests.Settings.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace Crawlstone.Engine.Tests.Scrape.Support;

// The app with a model set up, which answers each page as its test says, and everything it logs on record
public sealed class ModelFixture(PostgresServer server) : FixtureBase(server)
{
    public const string Key = "fake-model-key-0123456789";

    private readonly ConcurrentDictionary<string, ScriptedChatClient> _models = new();

    // Kept from the start, since a host that stops takes its services with it
    private string? _connectionString;

    public LogRecorder Logs { get; } = new();

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _connectionString = Host.Services
            .GetRequiredService<IConfiguration>()
            .GetValue<string>(PersistenceConfiguration.ConnectionStringKey);
    }

    // The model that is asked about every page with this text
    internal ScriptedChatClient ModelFor(string text) => _models.GetOrAdd(text, _ => new ScriptedChatClient());

    protected override void Configure(IWebHostBuilder builder)
    {
        builder.UseSetting(ChromeOptions.EnvironmentVariable, TestChrome.Path);
        builder.UseSetting("Llm:BaseUrl", "http://model.test/v1");
        builder.UseSetting("Llm:ApiKey", Key);
        builder.UseSetting("Llm:Model", "scripted");
        builder.ConfigureServices(services =>
        {
            Logs.Register(services);
            services.AddSingleton<IChatClientFactory>(new RoutingFactory(FindModel));
            services.AddSingleton<ScriptedOwners>();
            services.AddSingleton<IModelSettings>(provider => provider.GetRequiredService<ScriptedOwners>());
        });
    }

    // As after a restart: another host on the same database, with the same site and models
    public Task<IAlbaHost> StartAgainAsync() =>
        TestHost.StartAsync(builder =>
        {
            builder.UseSetting(PersistenceConfiguration.ConnectionStringKey, _connectionString);
            builder.UseSetting(ShutdownOptions.GracePeriodKey, "00:00:02");
            builder.UseSetting("Logging:LogLevel:Default", "Warning");
            builder.UseSetting(TelemetryConfiguration.OtlpEndpointVariable, "");

            // Or it would ask the developer's proxy for the test site, which answers a 502
            builder.UseSetting(EgressOptions.EnvironmentVariable, "");
            builder.ConfigureServices(ConfigureAgain);
            Configure(builder);
        });

    private void ConfigureAgain(IServiceCollection services)
    {
        services.RunWolverineInSoloMode();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IHostResolver>(Site.Resolver);
        services.Configure<FetchingOptions>(options =>
        {
            options.HostDelayMs = 0;
            options.AllowedPrivateHosts = [.. SiteHosts.All];
        });
    }

    private ScriptedChatClient FindModel(string page) =>
        _models.First(model => page.Contains(model.Key, StringComparison.Ordinal)).Value;

    private sealed class RoutingFactory(Func<string, ScriptedChatClient> find) : IChatClientFactory
    {
        public IChatClient Create(ModelAddress address) => new RoutingClient(find);
    }

    private sealed class RoutingClient(Func<string, ScriptedChatClient> find) : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options, CancellationToken cancellationToken)
        {
            var said = messages.ToList();

            return find(said[1].Text).GetResponseAsync(said, options, cancellationToken);
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey) => null;

        public void Dispose()
        {
        }
    }
}
