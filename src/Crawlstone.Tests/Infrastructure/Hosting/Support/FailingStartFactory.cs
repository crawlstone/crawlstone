using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Crawlstone.Tests.Infrastructure.Hosting.Support;

/// <summary>Ends a host that did not start: the framework's own factory leaves it, its exporters included.</summary>
public sealed class FailingStartFactory : WebApplicationFactory<Program>
{
    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, RateLimiterEnd>());
        var host = builder.Build();

        try
        {
            host.Start();
            return host;
        }
        catch
        {
            host.Dispose();
            throw;
        }
    }
}
