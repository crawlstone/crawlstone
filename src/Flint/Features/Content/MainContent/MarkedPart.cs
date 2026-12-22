using AngleSharp.Dom;

namespace Flint.Features.Content.MainContent;

/// <summary>What the page calls its content, with the text and the prose it holds without its frame.</summary>
public sealed record MarkedPart(IReadOnlyList<IElement> Elements, int Text, int Prose);
