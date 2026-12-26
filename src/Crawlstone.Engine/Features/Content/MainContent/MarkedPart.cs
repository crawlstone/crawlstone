using AngleSharp.Dom;

namespace Crawlstone.Engine.Features.Content.MainContent;

/// <summary>
/// What a page calls its content, and what it holds without its frame.
/// </summary>
/// <param name="Elements">The marked elements.</param>
/// <param name="Text">Visible characters.</param>
/// <param name="Prose">Characters in sentences.</param>
/// <param name="Unlinked">Characters that are no link.</param>
/// <param name="Headlines">Number of headlines.</param>
public sealed record MarkedPart(
    IReadOnlyList<IElement> Elements,
    int Text,
    int Prose,
    int Unlinked,
    int Headlines
);
