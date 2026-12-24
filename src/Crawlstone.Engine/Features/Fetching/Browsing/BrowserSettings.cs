using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

[RuntimeSettings("Browser", Order = 20)]
public sealed class BrowserSettings
{
    [Setting("Use the browser", "Loads pages that need their scripts, a wait or a screenshot in Chrome.")]
    public bool Enabled { get; set; } = true;

    [Setting("Pages at once", "How many pages Chrome has open at the same time, each some 100 to 300 MB of memory.")]
    [Range(1, 32)]
    public int MaxPages { get; set; } = 4;

    [Setting("Restart after", "How many pages one Chrome loads before a fresh one takes over.", Unit = "pages")]
    [Range(1, 10_000)]
    public int RecycleAfterPages { get; set; } = 100;

    [Setting("Quiet time", "How long a page must load nothing new to count as complete.", Unit = "ms")]
    [Range(50, 10_000)]
    public int SettleMs { get; set; } = 500;

    [Setting("Longest wait for quiet", "When a page that never rests is taken as it is.", Unit = "ms")]
    [Range(50, 60_000)]
    public int MaxSettleMs { get; set; } = 5_000;

    [Setting("Longest action", "How long one action of a request may take before the request fails.", Unit = "s")]
    [Range(1, 30)]
    public int ActionTimeoutSeconds { get; set; } = 30;

    [Setting("Skip media", "Leaves out video and sound, and images and fonts too when no picture is asked for.")]
    public bool BlockMedia { get; set; } = true;

    [Setting("Block ads", "Leaves out known hosts of ads, tracking and consent banners, unless a request wants them.")]
    public bool BlockAds { get; set; } = true;
}
