namespace Crawlstone.Engine.Tests.Testing.Fixtures;

// Every request as a proxy forwards it, over https
public sealed class ProductionFixture(PostgresServer server) : FixtureBase(server)
{
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        Host.BeforeEach(context => context.Request.Scheme = Uri.UriSchemeHttps);
    }
}
