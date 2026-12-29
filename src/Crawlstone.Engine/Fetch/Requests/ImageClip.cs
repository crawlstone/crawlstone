namespace Crawlstone.Engine.Fetch.Requests;

/// <summary>
/// A rectangle of a page in CSS pixels, measured from the page's upper left corner.
/// </summary>
/// <param name="X">Distance from the left.</param>
/// <param name="Y">Distance from the top.</param>
/// <param name="Width">Width.</param>
/// <param name="Height">Height.</param>
public sealed record ImageClip(double X, double Y, double Width, double Height);
