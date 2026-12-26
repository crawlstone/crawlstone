namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// The size of a browser window.
/// </summary>
/// <param name="Width">Width in CSS pixels.</param>
/// <param name="Height">Height in CSS pixels.</param>
public sealed record Viewport(int Width, int Height);
