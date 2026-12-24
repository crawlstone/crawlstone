using Crawlstone.Engine.Features.ApiKeys;
using Microsoft.AspNetCore.Hosting;

namespace Crawlstone.Engine.Tests.Features.Activity.Support;

// A key's requests are limited by the held clock, so each test takes a key of its own
public sealed class ActivityFixture(PostgresServer server) : FixtureBase(server)
{
    public const int RequestsPerMinute = 5;

    protected override void Configure(IWebHostBuilder builder) =>
        builder.UseSetting($"Crawlstone:Limits:{nameof(LimitsOptions.RequestsPerMinute)}", $"{RequestsPerMinute}");
}
