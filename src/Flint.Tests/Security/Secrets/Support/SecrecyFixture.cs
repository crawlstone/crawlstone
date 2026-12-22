using Flint.Features.Fetching.Browsing;
using Flint.Features.Proxies;
using Flint.Infrastructure.Settings;
using Flint.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Trace;

namespace Flint.Tests.Security.Secrets.Support;

// The whole app with its Chrome and a search provider, and everything it logs and traces on record
public sealed class SecrecyFixture(PostgresServer server) : FixtureBase(server)
{
    public const string SigningSecret = "fake-signing-secret-of-the-tests";

    public FullLog Log { get; } = new();

    public FullTrace Trace { get; } = new();

    // What the search provider answers, whatever it is asked
    public RequestDelegate Hits { get; set; } = SiteAnswers.Status(500);

    protected override void Configure(IWebHostBuilder builder)
    {
        Site.Host("127.0.0.1").Answer("/search", context => Hits(context));

        builder.UseSetting(ChromeOptions.EnvironmentVariable, TestChrome.Path);
        builder.UseSetting(KeyOf("Search:SearXng:BaseUrl"), $"http://127.0.0.1:{Site.Port}");
        builder.UseSetting(KeyOf("Webhooks:SigningSecret"), SigningSecret);
        builder.UseSetting(KeyOf($"Browser:{nameof(BrowserSettings.ActionTimeoutSeconds)}"), "5");
        builder.UseSetting(KeyOf($"Proxies:{nameof(ProxiesOptions.AllowedPrivateHosts)}:0"), "127.0.0.1");
        builder.ConfigureServices(services =>
        {
            services.AddLogging(logging => logging.AddProvider(Log).AddFilter<FullLog>(null, LogLevel.Trace));
            services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(Trace));
        });
    }

    private static string KeyOf(string path) => RuntimeSettingsRegistration.KeyOf(path);
}
