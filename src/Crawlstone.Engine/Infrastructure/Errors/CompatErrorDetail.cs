namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// One field of a refused <c>/v2</c> request.
/// </summary>
/// <param name="Path">The field, by the name the caller sent it under.</param>
/// <param name="Message">Why the field is refused.</param>
public sealed record CompatErrorDetail(string Path, string Message);
