namespace Crawlstone.Engine.Tests.Infrastructure.Critterstack.Retention.Support;

// Alone with its database, since a sweep looks at every table
public sealed class RetentionFixture(PostgresServer server) : FixtureBase(server);
