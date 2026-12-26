namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// A screenshot of a page.
/// </summary>
/// <param name="Content">The bytes of the image file.</param>
/// <param name="Format">The file format of <paramref name="Content"/>.</param>
public sealed record CapturedImage(byte[] Content, ImageFormat Format);
