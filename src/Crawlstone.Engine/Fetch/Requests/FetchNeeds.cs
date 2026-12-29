using Crawlstone.Engine.Fetch.Actions;

namespace Crawlstone.Engine.Fetch.Requests;

/// <summary>
/// What the caller wants done with the page, which decides whether a browser has to load it.
/// </summary>
/// <param name="Mode">When a browser is used.</param>
/// <param name="Wait">How long to wait after the page is ready.</param>
/// <param name="WaitSelector">CSS selector of an element to wait for, or <c>null</c>.</param>
/// <param name="Mobile">Whether the page is loaded as on a phone.</param>
/// <param name="BlockAds">Whether ads, tracking and consent banners are left out.</param>
/// <param name="Actions">The steps to run on the page, in order.</param>
/// <param name="Screenshot">The picture to take, or <c>null</c> for none.</param>
/// <param name="HostDelay">
/// The least time between two fetches at the host, or <c>null</c> for the settings' own.
/// </param>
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
    /// <summary>
    /// A page as it comes, over the cheapest way of fetching that gets it, such as plain HTTP.
    /// </summary>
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

    /// <summary>
    /// The size of the window, or <c>null</c> for the usual one.
    /// </summary>
    public Viewport? Viewport { get; init; }

    /// <summary>
    /// The colors the page is asked for.
    /// </summary>
    public PageColors ColorScheme { get; init; }

    /// <summary>
    /// Whether what frames of the page's own site show is part of the page.
    /// </summary>
    public bool IncludeFrames { get; init; } = true;

    /// <summary>
    /// Whether only a browser can do this.
    /// </summary>
    public bool RequiresBrowser =>
        Mode is BrowserMode.Always
        || Wait > TimeSpan.Zero
        || WaitSelector is not null
        || Mobile
        || Viewport is not null
        || ColorScheme is PageColors.Dark
        || Actions.Count > 0
        || Screenshot is not null;
}
