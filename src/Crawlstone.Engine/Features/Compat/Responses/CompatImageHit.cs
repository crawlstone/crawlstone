namespace Crawlstone.Engine.Features.Compat.Responses;

public sealed record CompatImageHit(
    string Title,
    string ImageUrl,
    int? ImageWidth,
    int? ImageHeight,
    string Url,
    int Position);
