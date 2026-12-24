namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// One after another, so the machine never runs more than a few pages at once
[CollectionDefinition(nameof(BrowserTestCollection))]
public sealed class BrowserTestCollection : ICollectionFixture<BrowserFixture>;
