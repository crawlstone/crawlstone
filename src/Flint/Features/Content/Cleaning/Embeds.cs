using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// A video or a known embed stays as a link to it, a drawing as its title
public static class Embeds
{
    private static readonly string[] Hosts =
    [
        "youtube.com", "youtube-nocookie.com", "youtu.be", "vimeo.com", "soundcloud.com", "spotify.com", "codepen.io",
        "dailymotion.com", "loom.com"
    ];

    public static void Replace(IElement body, CancellationToken cancellationToken)
    {
        foreach (var element in body.Elements(cancellationToken))
        {
            switch (element.LocalName)
            {
                case "svg":
                    ReplaceWithText(element, element.QuerySelector("title")?.TextContent.Trim() ?? "");
                    break;

                case "iframe" when IsKnown(element.GetAttribute("src")):
                    ReplaceWithLink(element, element.GetAttribute("src")!);
                    break;

                case "video" or "audio" when SourceOf(element) is { } source:
                    ReplaceWithLink(element, source);
                    break;
            }
        }
    }

    private static bool IsKnown(string? source) =>
        Uri.TryCreate(source, UriKind.Absolute, out var url) && Hosts.Any(host => IsHost(url.Host, host));

    private static bool IsHost(string actual, string known) =>
        actual == known || actual.EndsWith("." + known, StringComparison.Ordinal);

    private static string? SourceOf(IElement media) =>
        media.GetAttribute("src") ?? media.QuerySelector("source[src]")?.GetAttribute("src");

    private static void ReplaceWithLink(IElement element, string url)
    {
        var link = element.Owner!.CreateElement("a");
        link.SetAttribute("href", url);
        link.TextContent = element.GetAttribute("title")?.Trim() is { Length: > 0 } title ? title : url;

        var paragraph = element.Owner!.CreateElement("p");
        paragraph.AppendChild(link);
        element.Parent?.ReplaceChild(paragraph, element);
    }

    private static void ReplaceWithText(IElement element, string text)
    {
        var node = element.Owner!.CreateTextNode(text);
        element.Parent?.ReplaceChild(node, element);
    }
}
