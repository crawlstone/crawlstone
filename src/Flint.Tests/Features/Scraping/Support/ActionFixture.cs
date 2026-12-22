using Flint.Features.Fetching.Browsing;
using Flint.Infrastructure.Settings;
using Flint.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;

namespace Flint.Tests.Features.Scraping.Support;

// A host with a Chrome, whose actions give up sooner
public sealed class ActionFixture(PostgresServer server) : FixtureBase(server)
{
    public const int ActionSeconds = 5;

    protected override void Configure(IWebHostBuilder builder)
    {
        base.Configure(builder);
        builder.UseSetting(ChromeOptions.EnvironmentVariable, TestChrome.Path);
        builder.UseSetting(RuntimeSettingsRegistration.KeyOf("Browser:ActionTimeoutSeconds"), $"{ActionSeconds}");
    }
}
