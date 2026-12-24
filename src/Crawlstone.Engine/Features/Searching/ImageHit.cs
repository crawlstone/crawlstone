namespace Crawlstone.Engine.Features.Searching;

public sealed record ImageHit(
    int Position,
    string Title,
    string ImageUrl,
    int? ImageWidth,
    int? ImageHeight,
    string Url);
