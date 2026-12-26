namespace Crawlstone.Components.Jobs;

/// <summary>How far the page is with its job.</summary>
internal enum LoadState
{
    Loading,
    Forbidden,
    Missing,
    Failed,
    Ready
}
