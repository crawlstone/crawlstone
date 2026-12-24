namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>One field of a refused `/v2` request, by the name the caller sent it under.</summary>
public sealed record CompatErrorDetail(string Path, string Message);
