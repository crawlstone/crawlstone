using Microsoft.AspNetCore.Components;

namespace Flint.Components.Ui.Primitives;

internal static class ElementReferenceExtensions
{
    extension(ElementReference element)
    {
        /// <summary>
        /// Moves focus to the element where it still is; before its first render, once it left the page, and when the
        /// circuit is gone, it does nothing.
        /// </summary>
        public async ValueTask FocusIfRenderedAsync(bool preventScroll = false)
        {
            // A reference from no render yet has no context, and focusing it would throw instead of doing nothing
            if (element.Context is null) return;

            try
            {
                await element.FocusAsync(preventScroll);
            }
            catch (Exception exception) when (JsModule.IsGone(exception))
            {
                // Best effort: the element left before the browser heard of the focus, as a row scrolled away does
            }
        }
    }
}
