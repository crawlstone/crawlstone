namespace Crawlstone.Engine.Tests.Features.ApiKeys.Demo.Support;

// A database of its own, since the demo data fills whatever it is given
public sealed class ApiKeysDemoFixture(PostgresServer server) : FixtureBase(server);
