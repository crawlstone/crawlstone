using AngleSharp.Dom;

namespace Crawlstone.Engine.Features.Content.MainContent;

/// <summary>What the page calls its content, and what it holds without its frame.</summary>
public sealed record MarkedPart(
    IReadOnlyList<IElement> Elements,
    int Text,
    int Prose,
    int Unlinked,
    int Headlines
);
