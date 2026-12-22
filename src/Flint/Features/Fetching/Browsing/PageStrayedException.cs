namespace Flint.Features.Fetching.Browsing;

/// <summary>The page left the caller's site by itself, and the action was meant for that site.</summary>
internal sealed class PageStrayedException() : Exception("The page left the site that was asked for");
