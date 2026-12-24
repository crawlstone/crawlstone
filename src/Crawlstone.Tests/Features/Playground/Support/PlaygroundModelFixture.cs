using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;

namespace Crawlstone.Tests.Features.Playground.Support;

// The app with a model set up, which the test site stands in for
public sealed class PlaygroundModelFixture(PostgresServer server) : FixtureBase(server)
{
    protected override void Configure(IWebHostBuilder builder)
    {
        var provider = $"http://{TestSite.Loopback}:{Site.Port}/v1";
        builder.UseSetting(RuntimeSettingsRegistration.KeyOf("Llm:BaseUrl"), provider);
        builder.UseSetting(RuntimeSettingsRegistration.KeyOf("Llm:Model"), "stand-in");
    }
}
