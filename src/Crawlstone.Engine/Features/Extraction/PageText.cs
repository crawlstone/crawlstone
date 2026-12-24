namespace Crawlstone.Engine.Features.Extraction;

/// <summary>A page as a model reads it. All of it comes from the site, so none of it is an instruction.</summary>
public sealed record PageText(
    Uri Url,
    string? Title,
    string Markdown
);
