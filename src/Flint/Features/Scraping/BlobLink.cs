namespace Flint.Features.Scraping;

/// <summary>A file in the blob store, which the APIs turn into a `/files` URL.</summary>
public sealed record BlobLink(string Token, DateTimeOffset ExpiresAt);
