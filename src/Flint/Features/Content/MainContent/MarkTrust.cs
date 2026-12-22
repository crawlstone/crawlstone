namespace Flint.Features.Content.MainContent;

/// <summary>How much of the page's text a mark must hold, and how much of its prose may stand beside it.</summary>
public sealed record MarkTrust(double TextShare, double ProseBeside);
