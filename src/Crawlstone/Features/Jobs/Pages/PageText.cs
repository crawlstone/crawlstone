namespace Crawlstone.Features.Jobs.Pages;

/// <summary>One format of a page as text, cut where it is too long to send.</summary>
public sealed record PageText(string Title, string Language, string Text, bool IsCut);
