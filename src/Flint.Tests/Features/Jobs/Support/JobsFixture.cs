using Flint.Features.Scraping;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Jobs.Support;

public sealed class JobsFixture(PostgresServer server) : FixtureBase(server)
{
    public ScriptedScraper Scraper => (ScriptedScraper)Host.Services.GetRequiredService<IScraper>();

    protected override void Configure(IWebHostBuilder builder) =>
        builder.ConfigureTestServices(services =>
            services.AddSingleton<IScraper>(provider =>
                new ScriptedScraper(ActivatorUtilities.CreateInstance<Scraper>(provider))));
}
