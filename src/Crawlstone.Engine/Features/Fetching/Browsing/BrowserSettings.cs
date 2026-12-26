namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// How Crawlstone renders pages in Chrome.
/// </summary>
public sealed class BrowserSettings
{
    public const string Section = "Crawlstone:Browser";

    /// <summary>
    /// Whether pages that need scripts, a wait or a screenshot are loaded in Chrome.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// How many pages Chrome has open at the same time, each some 100 to 300 MB of memory.
    /// </summary>
    public int MaxPages { get; set; } = 4;

    /// <summary>
    /// How many pages one Chrome loads before a fresh one takes over.
    /// </summary>
    public int RecycleAfterPages { get; set; } = 100;

    /// <summary>
    /// How long a page must load nothing new to count as complete, in milliseconds.
    /// </summary>
    public int SettleMs { get; set; } = 500;

    /// <summary>
    /// After how many milliseconds a page that never rests is taken as it is.
    /// </summary>
    public int MaxSettleMs { get; set; } = 5_000;

    /// <summary>
    /// How long one action of a request may take before the request fails, in seconds; a timed wait has its own on top.
    /// </summary>
    public int ActionTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Whether video and sound are left out, and images and fonts too when no picture is asked for.
    /// </summary>
    public bool BlockMedia { get; set; } = true;

    /// <summary>
    /// Whether known hosts of ads, tracking and consent banners are left out, unless a request wants them.
    /// </summary>
    public bool BlockAds { get; set; } = true;
}
