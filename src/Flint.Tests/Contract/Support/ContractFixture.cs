using Flint.Tests.Testing.Site;
using Microsoft.AspNetCore.Hosting;
namespace Flint.Tests.Contract.Support;

public sealed class ContractFixture(PostgresServer server) : FixtureBase(server)
{
    protected override void Configure(IWebHostBuilder builder)
    {
        base.Configure(builder);
        builder.UseSetting("CHROME_PATH", TestChrome.Path);
    }
}
