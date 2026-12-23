namespace Crawlstone.Tests.Contract.Support;

[CollectionDefinition(nameof(ContractTestCollection))]
public sealed class ContractTestCollection : ICollectionFixture<ContractFixture>;
