namespace Flint.Features.Fetching.Judging;

internal enum PageState
{
    Ok,
    Blocked,
    Empty,
    NeedsScript,

    // There is a page, and its script holds more to read than it shows
    MayNeedScript
}
