using AngleSharp.Dom;
using Crawlstone.Features.Playground.Pages;

namespace Crawlstone.Tests.Features.Playground.Support;

public static class PlaygroundPageExtensions
{
    extension(IRenderedComponent<PlaygroundPage> cut)
    {
        // Doesn't wait for the run, which ends when the test lets it
        public void Submit() => _ = cut.Find("form.bar").SubmitAsync();

        public IElement Button(string text) =>
            cut.FindAll("button").First(button => button.TextContent.Trim() == text);

        public bool HasButton(string text) =>
            cut.FindAll("button").Any(button => button.TextContent.Trim() == text);

        public IElement Labelled(string label)
        {
            var named = cut.FindAll("label").First(element => element.TextContent.Trim() == label);
            return cut.Find($"#{named.GetAttribute("for")}");
        }

        public IElement ByName(string name) => cut.Find($"[aria-label=\"{name}\"]");

        public IElement MenuItem(string text) =>
            cut.FindAll("[role=menuitem]").First(item => item.TextContent.Trim() == text);

        public IReadOnlyList<string> Steps() =>
            [.. cut.FindAll(".actions h3").Select(heading => heading.TextContent.Trim())];

        public IReadOnlyList<string> ResultTabs() =>
            [.. cut.FindAll(".scraped [role=tab]").Select(tab => tab.TextContent.Trim())];
    }
}
