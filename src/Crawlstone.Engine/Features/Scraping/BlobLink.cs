namespace Crawlstone.Engine.Features.Scraping;

/// <summary>
/// A file in the blob store that a caller can fetch for a while.
/// </summary>
/// <param name="Url">The path of the file under <c>/files</c>; an API puts its own address in front of it.</param>
/// <param name="ExpiresAt">When the file stops being served.</param>
public sealed record BlobLink(string Url, DateTimeOffset ExpiresAt);
