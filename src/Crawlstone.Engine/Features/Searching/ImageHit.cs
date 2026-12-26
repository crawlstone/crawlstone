namespace Crawlstone.Engine.Features.Searching;

/// <summary>
/// An image a search found.
/// </summary>
/// <param name="Position">The place of the hit among those of its source, from 1.</param>
/// <param name="Title">The title of the image, empty when the provider told none.</param>
/// <param name="ImageUrl">The address of the image.</param>
/// <param name="ImageWidth">The width of the image in pixels, <c>null</c> when unknown.</param>
/// <param name="ImageHeight">The height of the image in pixels, <c>null</c> when unknown.</param>
/// <param name="Url">The address of the page the image is on.</param>
public sealed record ImageHit(
    int Position,
    string Title,
    string ImageUrl,
    int? ImageWidth,
    int? ImageHeight,
    string Url);
