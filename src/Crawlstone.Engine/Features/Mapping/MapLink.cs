namespace Crawlstone.Engine.Features.Mapping;

public sealed record MapLink(Uri Url, string? Title, string? Description, DateTimeOffset? LastModified);
