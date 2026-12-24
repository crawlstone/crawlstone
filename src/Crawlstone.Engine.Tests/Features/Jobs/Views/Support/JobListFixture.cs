namespace Crawlstone.Engine.Tests.Features.Jobs.Views.Support;

// A database of its own, since the list shows every job there is
public sealed class JobListFixture(PostgresServer server) : FixtureBase(server);
