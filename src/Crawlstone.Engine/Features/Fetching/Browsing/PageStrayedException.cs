namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>What the action was meant for is not there: the page, or its focus, is with another site.</summary>
internal sealed class PageStrayedException(string why = PageStrayedException.LeftBySelf) : Exception(why)
{
    public const string LeftBySelf = "The page left its site by itself";

    public const string FocusInFrame = "The focus was in a frame of another site";

    public const string FrameReadsAlong = "A frame of another site could read the text and can't be stopped";

    public const string LineLedAway = "A line break in the text led to another site";
}
