using System.Text;
using Crawlstone.Engine.Content.Requests;
using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Tests.Content.Support;

// A fetched body as a rung would hand it over
public static class ContentSources
{
    public const string Url = "https://docs.example.test/guide/page";

    // What is made of the cleaned page, which is all but the raw HTML
    public const ContentNeeds CleanedParts =
        ContentNeeds.Markdown | ContentNeeds.Html | ContentNeeds.Links | ContentNeeds.Images;

    public static FetchedPage Of(
        byte[] body, string? contentType = "text/html", bool rendered = false, string url = Url) =>
        new(
            RequestedUrl: new Uri(url),
            FinalUrl: new Uri(url),
            StatusCode: 200,
            ContentType: contentType,
            Headers: new Dictionary<string, string>(),
            Body: body,
            DeclaredEncoding: null,
            IsRendered: rendered,
            Screenshot: null,
            Actions: null);

    public static FetchedPage Html(string html, string url = Url) => Of(Encoding.UTF8.GetBytes(html), url: url);
}
