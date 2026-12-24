using Microsoft.AspNetCore.Hosting;

namespace Crawlstone.Engine.Tests.Features.Activity.Support;

// A database of its own, since the demo data fills whatever it is given
public sealed class ActivityDemoFixture(PostgresServer server) : FixtureBase(server)
{
    public const int Requests = 300;

    protected override void Configure(IWebHostBuilder builder) =>
        builder.UseSetting("seed-demo-requests", $"{Requests}");
}
