using Microsoft.AspNetCore.Components;

namespace Crawlstone.Tests.Components.Ui.DataDisplay.Support;

public static class RenderedComponentTextExtensions
{
    extension<TComponent>(IRenderedComponent<TComponent> cut) where TComponent : IComponent
    {
        // The trimmed text of every element the selector finds, in document order
        public IReadOnlyList<string> Texts(string selector) =>
        [
            .. cut
                .FindAll(selector)
                .Select(element => element.TextContent.Trim())
        ];
    }
}
