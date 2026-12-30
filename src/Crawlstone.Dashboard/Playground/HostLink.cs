namespace Crawlstone.Dashboard.Playground;

/// <summary>
/// A page of the host.
/// </summary>
/// <param name="Text">The words of the link.</param>
/// <param name="Href">Its address, relative to the app's.</param>
public sealed record HostLink(string Text, string Href);
