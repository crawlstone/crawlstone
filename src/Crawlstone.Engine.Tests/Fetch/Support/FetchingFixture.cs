using Crawlstone.Engine.Fetch.Options;
using Microsoft.AspNetCore.Hosting;

namespace Crawlstone.Engine.Tests.Fetch.Support;

// A small body limit, so a page over it costs a test nothing
public sealed class FetchingFixture(PostgresServer server) : FixtureBase(server)
{
    public const int MaxBodyMegabytes = 1;

    protected override void Configure(IWebHostBuilder builder) =>
        builder.UseSetting(
            $"Fetch:{nameof(FetchingOptions.MaxBodyMegabytes)}",
            $"{MaxBodyMegabytes}");
}
