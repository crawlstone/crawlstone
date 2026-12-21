using Flint.Features.Fetching;
using Flint.Features.Fetching.Addresses;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Fetching.Support;

// The app as it runs in production: real names, real addresses and the proxy of the environment
public sealed class LiveFixture(PostgresServer server) : FixtureBase(server)
{
    protected override void Configure(IWebHostBuilder builder)
    {
        builder.UseSetting(
            EgressOptions.EnvironmentVariable, Environment.GetEnvironmentVariable(EgressOptions.EnvironmentVariable));

        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IHostResolver, DnsHostResolver>();
            services.Configure<FetchingOptions>(options => options.AllowedPrivateHosts = []);
        });
    }
}
