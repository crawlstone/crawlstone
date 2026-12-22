using System.Collections.Concurrent;
using Flint.Features.Extraction.Models;
using Flint.Features.Fetching.Browsing;
using Flint.Infrastructure.Settings;
using Flint.Tests.Features.Extraction.Support;
using Flint.Tests.Features.Settings.Support;
using Flint.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Scraping.Support;

// The app with a model set up, which answers each page as its test says, and everything it logs on record
public sealed class ModelFixture(PostgresServer server) : FixtureBase(server)
{
    public const string Key = "fake-model-key-0123456789";

    private readonly ConcurrentDictionary<string, ScriptedChatClient> _models = new();

    public LogRecorder Logs { get; } = new();

    // The model that is asked about every page with this text
    internal ScriptedChatClient ModelFor(string text) => _models.GetOrAdd(text, _ => new ScriptedChatClient());

    protected override void Configure(IWebHostBuilder builder)
    {
        builder.UseSetting(ChromeOptions.EnvironmentVariable, TestChrome.Path);
        builder.UseSetting(RuntimeSettingsRegistration.KeyOf("Llm:BaseUrl"), "http://model.test/v1");
        builder.UseSetting(RuntimeSettingsRegistration.KeyOf("Llm:ApiKey"), Key);
        builder.UseSetting(RuntimeSettingsRegistration.KeyOf("Llm:Model"), "scripted");
        builder.ConfigureServices(services =>
        {
            Logs.Register(services);
            services.AddSingleton<IChatClientFactory>(new RoutingFactory(FindModel));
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
