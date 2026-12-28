using System.Text.Json;
using Crawlstone.Engine.Extraction;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Testing.Options;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Extraction.Support;

// The extractor as the app builds it, against a provider on the loopback address
internal sealed class ModelSite : IAsyncDisposable
{
    public const string ChatPath = "/v1/chat/completions";

    private readonly ServiceProvider _services;

    private readonly TestSite _site;

    private ModelSite(TestSite site, LlmOptions options)
    {
        var services = new ServiceCollection();
        services.AddExtraction();
        services.AddSingleton<TimeProvider>(new EagerClock());
        services.AddSingleton(provider => new NetworkClock(provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IOptionsMonitor<LlmOptions>>(new FixedOptions<LlmOptions>(options));
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(Logs));

        _site = site;
        _services = services.BuildServiceProvider();
    }

    public FullLog Logs { get; } = new();

    public SiteHost Provider => _site.Host("127.0.0.1");

    public IPageExtractor Extractor => _services.GetRequiredService<IPageExtractor>();

    public IServiceProvider Services => _services;

    public ISettingsTest Trial => _services.GetRequiredService<ISettingsTest>();

    public static async Task<ModelSite> StartAsync(ExtractionTestData data)
    {
        var site = new TestSite();
        await site.StartAsync();

        var options = new LlmOptions
        {
            BaseUrl = $"http://127.0.0.1:{site.Port}/v1",
            ApiKey = data.Key,
            Model = data.Model
        };

        return new ModelSite(site, options);
    }

    public static RequestDelegate Answer(string text) =>
        Json(new
        {
            id = "chat-1",
            created = 1,
            model = "any",
            @object = "chat.completion",
            choices = new[] { new { index = 0, finish_reason = "stop", message = new { role = "assistant", content = text } } },
            usage = new { prompt_tokens = 12, completion_tokens = 3, total_tokens = 15 }
        });

    public static RequestDelegate Json(object answer, int status = 200) =>
        SiteAnswers.Text(JsonSerializer.Serialize(answer), "application/json", status);

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await _site.DisposeAsync();
    }
}
