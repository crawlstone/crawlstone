namespace Crawlstone.Engine.Tests.Features.ApiKeys.Support;

// The clock and the settings are shared, so the tests that move them run one after the other
[CollectionDefinition(nameof(ApiKeysTestCollection))]
public sealed class ApiKeysTestCollection : ICollectionFixture<ApiKeysFixture>;
