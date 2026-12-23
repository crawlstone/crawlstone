using Microsoft.AspNetCore.Components.Web;
using Crawlstone.Components.Ui.DataDisplay;

namespace Crawlstone.Tests.Components.Ui.DataDisplay.Support;

public static class CodeBlockExtensions
{
    extension(IRenderedComponent<CodeBlock> cut)
    {
        public IReadOnlyList<string> CodeLines() =>
        [
            .. cut
                .FindAll(".code-block-line")
                .Select(line => line.TextContent)
        ];

        public IReadOnlyList<string?> LineNumbers() =>
        [
            .. cut
                .FindAll(".code-block-line")
                .Select(line => line.GetAttribute("data-line-number"))
        ];

        public string? CopyIcon() => cut.Find(".code-block-actions button svg").GetAttribute("data-icon");

        public Task CopyAsync() => cut.Find(".code-block-actions button").ClickAsync(new MouseEventArgs());
    }
}
