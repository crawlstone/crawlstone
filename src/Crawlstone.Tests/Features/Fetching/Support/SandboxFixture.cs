using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;

namespace Crawlstone.Tests.Features.Fetching.Support;

// The host on a system that refuses Chrome its sandbox
public sealed class SandboxFixture(PostgresServer server) : FixtureBase(server)
{
    private readonly ScriptedChrome _chrome = ScriptedChrome.WithoutSandbox(TestChrome.Path);

    protected override void Configure(IWebHostBuilder builder) =>
        builder.UseSetting(ChromeOptions.EnvironmentVariable, _chrome.Path);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        _chrome.Dispose();
    }
}
