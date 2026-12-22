namespace Flint.Tests.Features.Playground.Support;

public sealed class PlaygroundFixture(PostgresServer server) : FixtureBase(server);
