using Microsoft.AspNetCore.Hosting;

namespace Crawlstone.Engine.Tests.Features.Searching.Support;

// The app as it is after an operator emptied the SearXNG address and entered no key
public sealed class NoProviderFixture(PostgresServer server) : FixtureBase(server)
{
    protected override void Configure(IWebHostBuilder builder) =>
        builder.UseSetting("Crawlstone:Search:SearXng:BaseUrl", "");
}
