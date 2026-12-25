namespace Crawlstone.Engine.Features.Fetching.Browsing;

public sealed class BrowserSettings
{
    public const string Section = "Crawlstone:Browser";

    // Loads pages that need their scripts, a wait or a screenshot in Chrome
    public bool Enabled { get; set; } = true;

    // How many pages Chrome has open at the same time, each some 100 to 300 MB of memory
    public int MaxPages { get; set; } = 4;

    // How many pages one Chrome loads before a fresh one takes over
    public int RecycleAfterPages { get; set; } = 100;

    // How long a page must load nothing new to count as complete, in ms
    public int SettleMs { get; set; } = 500;

    // When a page that never rests is taken as it is, in ms
    public int MaxSettleMs { get; set; } = 5_000;

    // How long one action of a request may take before the request fails, in s
    public int ActionTimeoutSeconds { get; set; } = 30;

    // Leaves out video and sound, and images and fonts too when no picture is asked for
    public bool BlockMedia { get; set; } = true;

    // Leaves out known hosts of ads, tracking and consent banners, unless a request wants them
    public bool BlockAds { get; set; } = true;
}
