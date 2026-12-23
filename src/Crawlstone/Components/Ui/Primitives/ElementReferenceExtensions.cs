using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.Primitives;

internal static class ElementReferenceExtensions
{
    extension(ElementReference element)
    {
        /// <summary>
        /// Moves focus to the element where it still is; before its first render, once it left the page, and when the
        /// circuit is gone, it does nothing.
        /// </summary>
        public async ValueTask FocusIfRenderedAsync(bool preventScroll = false) =>
            await element.TryFocusAsync(preventScroll);

        /// <summary>The same, and true once the browser said that it was there to be focused.</summary>
        public async ValueTask<bool> TryFocusAsync(bool preventScroll = false)
        {
            // A reference from no render yet has no context, and focusing it would throw instead of doing nothing
            if (element.Context is null) return false;

            try
            {
                await element.FocusAsync(preventScroll);
                return true;
            }
            catch (Exception exception) when (JsModule.IsGone(exception))
            {
                // Best effort: the element left before the browser heard of the focus, as a row scrolled away does
                return false;
            }
        }
    }
}
