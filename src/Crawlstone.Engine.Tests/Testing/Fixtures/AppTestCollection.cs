namespace Crawlstone.Engine.Tests.Testing.Fixtures;

// For tests that only read, or write nothing but their own streams; a slice that lists everything gets its own
[CollectionDefinition(nameof(AppTestCollection))]
public sealed class AppTestCollection : ICollectionFixture<AppFixture>;
