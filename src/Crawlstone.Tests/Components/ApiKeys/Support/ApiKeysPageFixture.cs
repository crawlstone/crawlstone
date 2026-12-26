namespace Crawlstone.Tests.Components.ApiKeys.Support;

// A database of its own, since the page lists every key and each test starts without one
public sealed class ApiKeysPageFixture(PostgresServer server) : FixtureBase(server);
