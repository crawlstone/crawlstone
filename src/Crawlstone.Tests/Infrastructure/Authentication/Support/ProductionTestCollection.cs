namespace Crawlstone.Tests.Infrastructure.Authentication.Support;

[CollectionDefinition(nameof(ProductionTestCollection))]
public sealed class ProductionTestCollection : ICollectionFixture<ProductionFixture>;
