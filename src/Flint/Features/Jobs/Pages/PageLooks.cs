using Flint.Components.Ui.Primitives;

namespace Flint.Features.Jobs.Pages;

// The tone of a page's state
internal static class PageLooks
{
    public static Tone ToneOf(JobPageState state) =>
        state switch
        {
            JobPageState.Completed => Tone.Success,
            JobPageState.Failed => Tone.Danger,
            JobPageState.Dispatched => Tone.Info,
            _ => Tone.Neutral
        };
}
