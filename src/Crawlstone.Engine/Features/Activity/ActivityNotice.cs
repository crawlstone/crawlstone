namespace Crawlstone.Engine.Features.Activity;

/// <summary>
/// A notice on the activity page that something is down.
/// </summary>
/// <param name="Text">What is down.</param>
/// <param name="Link">The dashboard path where to look, as <c>/proxies</c>.</param>
/// <param name="LinkText">The words of the link.</param>
public sealed record ActivityNotice(string Text, string Link, string LinkText);
