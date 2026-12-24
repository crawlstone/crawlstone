namespace Crawlstone.Engine.Tests.Testing.Fixtures;

// The Engine as any host gets it: in Production, where a key is all that opens it
public sealed class AppFixture(PostgresServer server) : FixtureBase(server);
