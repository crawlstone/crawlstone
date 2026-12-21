using System.Text;
using Flint.Features.Content;

namespace Flint.Tests.Features.Content.Support;

// A fetched body as a rung would hand it over
public static class ContentSources
{
    public const string Url = "https://docs.example.test/guide/page";

    public static ContentSource Of(
        byte[] body, string? contentType = "text/html", bool rendered = false, string url = Url) =>
        new(
            FinalUrl: new Uri(url),
            ContentType: contentType,
            Headers: new Dictionary<string, string>(),
            Body: body,
            DeclaredEncoding: null,
            IsRendered: rendered);

    public static ContentSource Html(string html, string url = Url) => Of(Encoding.UTF8.GetBytes(html), url: url);
}
