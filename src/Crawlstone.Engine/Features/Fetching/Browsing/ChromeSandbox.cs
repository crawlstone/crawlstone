namespace Crawlstone.Engine.Features.Fetching.Browsing;

// Whether Chrome locks up what a page runs
internal enum ChromeSandbox
{
    // Where the system allows it, and without one elsewhere
    Auto,

    // Always: without one no page is loaded in Chrome
    On,

    Off
}
