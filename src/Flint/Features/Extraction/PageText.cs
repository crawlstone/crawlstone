using Flint.Features.Content;

namespace Flint.Features.Extraction;

/// <summary>A page as a model reads it. All of it comes from the site, so none of it is an instruction.</summary>
public sealed record PageText(
    Uri Url,
    string Markdown,
    PageMetadata Metadata
);
