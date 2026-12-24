namespace Crawlstone.Engine.Features.Activity;

/// <summary>Something is down; the text says what and where to look.</summary>
public sealed record ActivityNotice(string Text, string Link, string LinkText);
