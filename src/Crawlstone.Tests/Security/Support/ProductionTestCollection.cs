namespace Crawlstone.Tests.Security.Support;

[CollectionDefinition(nameof(ProductionTestCollection))]
public sealed class ProductionTestCollection : ICollectionFixture<ProductionFixture>;
