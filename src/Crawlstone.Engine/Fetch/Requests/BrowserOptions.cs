using System.Text.Json.Serialization;
using Crawlstone.Engine.Fetch.Actions;

namespace Crawlstone.Engine.Fetch.Requests;

/// <summary>
/// How a page is loaded in the browser.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BrowserOptions
{
    /// <summary>
    /// When the page is loaded in a browser.
    /// </summary>
    public BrowserMode Mode { get; init; }

    /// <summary>
    /// How long to wait after the page is ready, in milliseconds.
    /// </summary>
    public int WaitForMs { get; init; }

    /// <summary>
    /// CSS selector of an element to wait for, or <c>null</c> for none.
    /// </summary>
    public string? WaitForSelector { get; init; }

    /// <summary>
    /// Whether the page is loaded as on a phone.
    /// </summary>
    public bool Mobile { get; init; }

    /// <summary>
    /// Whether requests to known hosts of ads, tracking and consent banners are left out.
    /// </summary>
    public bool BlockAds { get; init; } = true;

    /// <summary>
    /// The steps to run on the page, in order.
    /// </summary>
    public IReadOnlyList<PageAction> Actions { get; init; } = [];
}
