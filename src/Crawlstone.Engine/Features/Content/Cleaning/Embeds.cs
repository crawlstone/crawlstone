using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

/// <summary>
/// Keeps a video or known embed as a link to it, and a drawing as its title.
/// </summary>
public sealed class Embeds(PageElements elements)
{
    private static readonly string[] Hosts =
    [
        "youtube.com", "youtube-nocookie.com", "youtu.be", "vimeo.com", "soundcloud.com", "spotify.com", "codepen.io",
        "dailymotion.com", "loom.com"
    ];

    private readonly Descendants _titles = Descendants.Of(elements.Where(element => element.LocalName == "title"));

    private readonly Descendants _sources = Descendants.Of(elements.Where(IsSource));

    public string TitleOf(IElement drawing) =>
        _titles.FirstIn(drawing)?.TextContent.Trim()
        ?? (drawing.GetAttribute("aria-hidden") == "true" ? null : drawing.GetAttribute("aria-label"))
        ?? "";

    /// <summary>
    /// The address a frame or a video is a link to, null when it shows nothing to link.
    /// </summary>
    public string? AddressOf(IElement element) =>
        element.LocalName switch
        {
            "iframe" when IsKnown(element.GetAttribute("src")) => element.GetAttribute("src"),

            "video" or "audio" => element.GetAttribute("src") ?? _sources.FirstIn(element)?.GetAttribute("src"),

            _ => null
        };

    private static bool IsSource(IElement element) => element.LocalName == "source" && element.HasAttribute("src");

    private static bool IsKnown(string? source) =>
        Uri.TryCreate(source, UriKind.Absolute, out var url) && Hosts.Any(host => IsHost(url.Host, host));

    private static bool IsHost(string actual, string known) =>
        actual == known || actual.EndsWith("." + known, StringComparison.Ordinal);
}
