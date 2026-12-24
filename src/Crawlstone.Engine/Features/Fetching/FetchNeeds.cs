namespace Crawlstone.Engine.Features.Fetching;

/// <summary>What the caller wants done with the page, which decides whether a browser has to load it.</summary>
public sealed record FetchNeeds(
    BrowserMode Mode,
    TimeSpan Wait,
    string? WaitSelector,
    bool Mobile,
    bool BlockAds,
    IReadOnlyList<PageAction> Actions,
    ScreenshotSpec? Screenshot,
    TimeSpan? HostDelay)
{
    /// <summary>A page as it comes, over the cheapest rung that gets it.</summary>
    public static FetchNeeds Plain { get; } =
        new(
            Mode: BrowserMode.Auto,
            Wait: TimeSpan.Zero,
            WaitSelector: null,
            Mobile: false,
            BlockAds: true,
            Actions: [],
            Screenshot: null,
            HostDelay: null
        );

    public bool RequiresBrowser =>
        Mode is BrowserMode.Always
        || Wait > TimeSpan.Zero
        || WaitSelector is not null
        || Mobile
        || Actions.Count > 0
        || Screenshot is not null;
}
