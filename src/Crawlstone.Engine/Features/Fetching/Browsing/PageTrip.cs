namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>One way of the page to another address, with every redirect on it.</summary>
internal sealed class PageTrip(string id, Uri first)
{
    public string Id { get; } = id;

    public Uri First { get; } = first;

    /// <summary>Where it stands, which is what Chrome was last allowed to ask for.</summary>
    public Uri Address { get; set; } = first;

    /// <summary>Whether an action of the caller began it, not the page by itself.</summary>
    public bool IsLed { get; set; }

    /// <summary>Whether Chrome has sent its first request, after which nothing holds the page back.</summary>
    public bool HasLeft { get; set; }
}
