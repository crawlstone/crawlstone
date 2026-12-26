using Crawlstone.Engine.Fetching;
using Crawlstone.Engine.Fetching.Addresses;
using Crawlstone.Engine.Fetching.Browsing;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetching.Support;

// The app as it runs in production: real names, real addresses and the proxy of the environment
public sealed class LiveFixture(PostgresServer server) : FixtureBase(server)
{
    protected override void Configure(IWebHostBuilder builder)
    {
        builder.UseSetting(
            EgressOptions.EnvironmentVariable, Environment.GetEnvironmentVariable(EgressOptions.EnvironmentVariable));

        builder.UseSetting(ChromeOptions.EnvironmentVariable, TestChrome.Path);

        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IHostResolver, DnsHostResolver>();
            services.Configure<FetchingOptions>(options => options.AllowedPrivateHosts = []);
        });
    }
}
