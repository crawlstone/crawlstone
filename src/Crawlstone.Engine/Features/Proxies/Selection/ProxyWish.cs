namespace Crawlstone.Engine.Features.Proxies.Selection;

/// <summary>What a page asks of a proxy: the site, the country it would like and the proxies it had already.</summary>
public sealed record ProxyWish(string Host, string? Country, IReadOnlyCollection<Guid> Excluded);
