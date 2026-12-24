namespace Crawlstone.Engine.Features.Compat.Responses;

public sealed record CompatPageError(
    Guid Id,
    DateTime? Timestamp,
    string Url,
    string? Code,
    string Error
);
