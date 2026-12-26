namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// An image a search found.
/// </summary>
/// <param name="Title">The title of the image.</param>
/// <param name="ImageUrl">The address of the image.</param>
/// <param name="ImageWidth">The width of the image in pixels, <c>null</c> when unknown.</param>
/// <param name="ImageHeight">The height of the image in pixels, <c>null</c> when unknown.</param>
/// <param name="Url">The address of the page the image is on.</param>
/// <param name="Position">The place of the hit among the images, from 1.</param>
public sealed record CompatImageHit(
    string Title,
    string ImageUrl,
    int? ImageWidth,
    int? ImageHeight,
    string Url,
    int Position);
