using System.Text;
using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// Pages as a rung hands them to the judge
public static class FetchedPages
{
    private static readonly Uri Url = new("https://judged.example/");

    public static FetchedPage Html(string html, int status = 200) => Of(html, "text/html; charset=utf-8", status);

    public static FetchedPage Of(string text, string? contentType, int status = 200) =>
        new(
            RequestedUrl: Url,
            FinalUrl: Url,
            StatusCode: status,
            ContentType: contentType,
            Headers: new Dictionary<string, string>(),
            Body: Encoding.UTF8.GetBytes(text),
            DeclaredEncoding: null,
            IsRendered: false,
            Screenshot: null,
            Actions: null
        );

    extension(FetchedPage page)
    {
        public FetchedPage With(string header, string value) =>
            page with
            {
                Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    [header] = value
                }
            };
    }
}
