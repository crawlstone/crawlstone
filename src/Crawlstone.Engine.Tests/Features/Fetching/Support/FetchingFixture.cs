using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Infrastructure.Settings;
using Microsoft.AspNetCore.Hosting;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// A small body limit, so a page over it costs a test nothing
public sealed class FetchingFixture(PostgresServer server) : FixtureBase(server)
{
    public const int MaxBodyMegabytes = 1;

    protected override void Configure(IWebHostBuilder builder) =>
        builder.UseSetting(
            RuntimeSettingsRegistration.KeyOf($"Fetching:{nameof(FetchingOptions.MaxBodyMegabytes)}"),
            $"{MaxBodyMegabytes}");
}
