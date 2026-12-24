namespace Crawlstone.Engine.Tests.Infrastructure.Retention.Support;

[CollectionDefinition(nameof(RetentionTestCollection))]
public sealed class RetentionTestCollection : ICollectionFixture<RetentionFixture>;
