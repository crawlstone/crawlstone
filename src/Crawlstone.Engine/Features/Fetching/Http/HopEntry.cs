namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>
/// Asks for leave before each hop of a chain and holds the place until the hop is done, never across two of them.
/// </summary>
internal delegate Task<IDisposable?> HopEntry(Uri url, bool isNewOrigin, CancellationToken cancellationToken);
