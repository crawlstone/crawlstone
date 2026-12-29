using Crawlstone.Engine.Activity.Log;

namespace Crawlstone.Engine.Scrape.Requests;

// A file a caller sent to be read like a page; it is opened once it has a slot, so few are in memory at once
internal sealed record UploadedFile(string Name, string? ContentType, Func<Stream> Open)
{
    // Stands where a page has its URL, and leads nowhere
    public static Uri Address { get; } = new("file:///upload");

    // Whether the request log keeps neither the name nor the options, which can tell what the file says
    public bool IsPrivate { get; init; }

    public void Describe(RequestEntry entry, string options)
    {
        if (IsPrivate) entry.DescribeFile(name: null, "{}");
        else entry.DescribeFile(Name, options);
    }
}
