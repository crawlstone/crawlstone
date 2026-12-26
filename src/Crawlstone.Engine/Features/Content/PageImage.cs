namespace Crawlstone.Engine.Features.Content;

/// <summary>
/// An image of a page.
/// </summary>
/// <param name="Url">Absolute address of the image.</param>
/// <param name="Alt">Alt text, <c>null</c> when there is none.</param>
public sealed record PageImage(string Url, string? Alt);
