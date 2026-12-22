namespace Flint.Tests.Contract.Support;

public sealed class ContractFixture(PostgresServer server) : FixtureBase(server);
