namespace Crawlstone.Engine.Features.Content;

/// <summary>Which parts of a page are wanted; metadata and discovered links are always there.</summary>
[Flags]
public enum ContentNeeds
{
    Nothing = 0,
    Markdown = 1,
    Html = 2,
    RawHtml = 4,
    Links = 8,
    Images = 16
}
