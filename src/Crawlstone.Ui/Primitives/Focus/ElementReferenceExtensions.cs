using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Primitives.Focus;

public static class ElementReferenceExtensions
{
    extension(ElementReference element)
    {
        /// <summary>
        /// Moves focus to the element; does nothing before the first render or once element or circuit is gone.
        /// </summary>
        public async ValueTask FocusIfRenderedAsync(bool preventScroll = false) =>
            await element.TryFocusAsync(preventScroll);

        /// <summary>
        /// Like <see cref="FocusIfRenderedAsync"/>, and true when the browser had the element to focus.
        /// </summary>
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
