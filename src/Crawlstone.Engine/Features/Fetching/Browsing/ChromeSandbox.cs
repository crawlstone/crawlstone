namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>Whether Chrome locks up what a page runs.</summary>
internal enum ChromeSandbox
{
    /// <summary>Where the system allows it, and without one elsewhere.</summary>
    Auto,

    /// <summary>Always: without one no page is loaded in Chrome.</summary>
    On,

    Off
}
