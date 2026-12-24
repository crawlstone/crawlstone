namespace Crawlstone.Engine.Features.Scraping;

/// <summary>A file in the blob store, whose path under `/files` the APIs put their own address in front of.</summary>
public sealed record BlobLink(string Url, DateTimeOffset ExpiresAt);
