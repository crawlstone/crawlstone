using Flint.Features.Fetching;
using Flint.Features.Fetching.Browsing;
using Flint.Infrastructure.Settings;
using Flint.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;

namespace Flint.Tests.Features.Fetching.Support;

// The host with its Chrome, and a body limit a test page can exceed
public sealed class BrowserFixture(PostgresServer server) : FixtureBase(server)
{
    public const int MaxBodyMegabytes = 1;

    protected override void Configure(IWebHostBuilder builder)
    {
        builder.UseSetting(ChromeOptions.EnvironmentVariable, TestChrome.Path);
        builder.UseSetting(
            RuntimeSettingsRegistration.KeyOf($"Fetching:{nameof(FetchingOptions.MaxBodyMegabytes)}"),
            $"{MaxBodyMegabytes}");
    }
}
