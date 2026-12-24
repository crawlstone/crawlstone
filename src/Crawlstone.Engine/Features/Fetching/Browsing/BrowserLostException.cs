namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>Chrome ended while a page was open or about to be; the page may be fine in the next one.</summary>
internal sealed class BrowserLostException(Exception cause) : Exception("Chrome ended while it had the page", cause);
