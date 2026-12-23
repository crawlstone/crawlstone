namespace Crawlstone.Tests.Testing.Fixtures;

// The host as a developer runs it: Development, the fake admin signed in
public sealed class AppFixture(PostgresServer server) : FixtureBase(server);
