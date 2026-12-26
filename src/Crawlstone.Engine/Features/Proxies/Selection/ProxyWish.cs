namespace Crawlstone.Engine.Features.Proxies.Selection;

/// <summary>
/// What a page asks of a proxy.
/// </summary>
/// <param name="Host">The host of the site.</param>
/// <param name="Country">The two-letter country code the page would like, <c>null</c> for any.</param>
/// <param name="Excluded">The ids of the proxies the page had already.</param>
public sealed record ProxyWish(string Host, string? Country, IReadOnlyCollection<Guid> Excluded);
