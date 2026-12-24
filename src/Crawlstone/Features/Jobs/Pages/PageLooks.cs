using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Views;
using Crawlstone.Ui.Primitives;

namespace Crawlstone.Features.Jobs.Pages;

// The tone of a page's state
internal static class PageLooks
{
    public static Tone ToneOf(JobPageRow page) =>
        page.State switch
        {
            JobPageState.Completed when page.StatusCode >= 400 => Tone.Warning,
            JobPageState.Completed => Tone.Success,
            JobPageState.Failed => Tone.Danger,
            JobPageState.Dispatched => Tone.Info,
            _ => Tone.Neutral
        };
}
