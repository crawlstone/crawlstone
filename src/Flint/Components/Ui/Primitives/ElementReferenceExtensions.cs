using Microsoft.AspNetCore.Components;

namespace Flint.Components.Ui.Primitives;

internal static class ElementReferenceExtensions
{
    extension(ElementReference element)
    {
        // A reference from no render yet has no context, and focusing it would throw instead of doing nothing
        public ValueTask FocusIfRenderedAsync() =>
            element.Context is null
                ? ValueTask.CompletedTask
                : element.FocusAsync();
    }
}
