using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Fetch.Options;

/// <summary>
/// <see cref="BrowserSettings"/> as the dashboard edits them.
/// </summary>
public static class BrowserSection
{
    public static EditableSection Editable { get; } = new(
        BrowserSettings.Section,
        "Browser",
        [
            new(
                Name: nameof(BrowserSettings.Enabled),
                Label: "Use the browser",
                Help: "Loads pages that need their scripts, a wait or a screenshot in Chrome."),
            new(
                Name: nameof(BrowserSettings.MaxPages),
                Label: "Pages at once",
                Help: "How many pages Chrome has open at the same time, each some 100 to 300 MB of memory."),
            new(
                Name: nameof(BrowserSettings.RecycleAfterPages),
                Label: "Restart after",
                Help: "How many pages one Chrome loads before a fresh one takes over.")
            {
                Unit = "pages"
            },
            new(
                Name: nameof(BrowserSettings.SettleMs),
                Label: "Quiet time",
                Help: "How long a page must load nothing new to count as complete.")
            {
                Unit = "ms"
            },
            new(
                Name: nameof(BrowserSettings.MaxSettleMs),
                Label: "Longest wait for quiet",
                Help: "When a page that never rests is taken as it is.")
            {
                Unit = "ms"
            },
            new(
                Name: nameof(BrowserSettings.ActionTimeoutSeconds),
                Label: "Longest action",
                Help: "How long one action of a request may take before the request fails.")
            {
                Unit = "seconds"
            },
            new(
                Name: nameof(BrowserSettings.BlockMedia),
                Label: "Skip media",
                Help: "Leaves out video and sound, and images and fonts too when no picture is asked for."),
            new(
                Name: nameof(BrowserSettings.BlockAds),
                Label: "Block ads",
                Help: "Leaves out known hosts of ads, tracking and consent banners, unless a request wants them.")
        ])
    {
        Description = "When and how pages are loaded in Chrome."
    };
}
