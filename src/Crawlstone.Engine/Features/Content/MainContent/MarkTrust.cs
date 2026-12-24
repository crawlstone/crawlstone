namespace Crawlstone.Engine.Features.Content.MainContent;

/// <summary>The share of the text a mark must hold, and the most of the prose and unlinked text beside it.</summary>
public sealed record MarkTrust(double TextShare, double ProseBeside, double UnlinkedBeside);
