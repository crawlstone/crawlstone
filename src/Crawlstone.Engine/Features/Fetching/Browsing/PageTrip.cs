namespace Crawlstone.Engine.Features.Fetching.Browsing;

// One way of the page to another address, with every redirect on it
internal sealed class PageTrip(string id, Uri first)
{
    public string Id { get; } = id;

    public Uri First { get; } = first;

    // Where it stands, which is what Chrome was last allowed to ask for
    public Uri Address { get; set; } = first;

    // Whether an action of the caller began it, not the page by itself
    public bool IsLed { get; set; }

    // Whether Chrome has sent its first request, after which nothing holds the page back
    public bool HasLeft { get; set; }
}
