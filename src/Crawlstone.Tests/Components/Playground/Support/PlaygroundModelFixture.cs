using Crawlstone.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;

namespace Crawlstone.Tests.Components.Playground.Support;

// The app with a model set up, which the test site stands in for
public sealed class PlaygroundModelFixture(PostgresServer server) : FixtureBase(server)
{
    protected override void Configure(IWebHostBuilder builder)
    {
        var provider = $"http://{TestSite.Loopback}:{Site.Port}/v1";
        builder.UseSetting("Crawlstone:Llm:BaseUrl", provider);
        builder.UseSetting("Crawlstone:Llm:Model", "stand-in");
    }
}
