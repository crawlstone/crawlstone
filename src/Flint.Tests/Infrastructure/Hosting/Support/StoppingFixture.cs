namespace Flint.Tests.Infrastructure.Hosting.Support;

// A host of one test, which stops it
public sealed class StoppingFixture(PostgresServer server) : FixtureBase(server);
