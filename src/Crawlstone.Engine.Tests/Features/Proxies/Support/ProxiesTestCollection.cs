namespace Crawlstone.Engine.Tests.Features.Proxies.Support;

// The pool and the clock are shared, so these tests run one after the other
[CollectionDefinition(nameof(ProxiesTestCollection))]
public sealed class ProxiesTestCollection : ICollectionFixture<ProxiesFixture>;
