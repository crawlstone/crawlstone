namespace Crawlstone.Engine.Features.Content.MainContent;

/// <summary>
/// How much of a page a marked part must hold, and how much may stand beside it.
/// </summary>
/// <param name="TextShare">Smallest share of the text of the page the part must hold.</param>
/// <param name="ProseBeside">Largest share of the prose that may stand beside it.</param>
/// <param name="UnlinkedBeside">Largest share of the unlinked text that may stand beside it.</param>
public sealed record MarkTrust(double TextShare, double ProseBeside, double UnlinkedBeside);
