using System.Net.Http.Headers;
using System.Text;

namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>What a server sent back; a redirect's body is never read.</summary>
internal sealed record HttpAnswer(Uri Url, int StatusCode, IReadOnlyDictionary<string, string> Headers, byte[] Body)
{
    // Where a redirect points, as the server wrote it
    public string? Location => StatusCode is 301 or 302 or 303 or 307 or 308 ? HeaderOrNull("Location") : null;

    public string? ContentType => HeaderOrNull("Content-Type");

    public bool IsSuccess => StatusCode is >= 200 and < 300;

    public Encoding? DeclaredEncoding => MediaTypes.EncodingOf(ContentType);

    public static HttpAnswer Of(Uri url, HttpResponseMessage response, byte[] body)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        AddTo(headers, response.Headers);
        AddTo(headers, response.Content.Headers);

        return new HttpAnswer(url, (int)response.StatusCode, headers, body);
    }

    // As sent, since the typed headers drop what doesn't parse
    private static void AddTo(Dictionary<string, string> target, HttpHeaders source)
    {
        foreach (var (name, values) in source.NonValidated)
        {
            target[name] = string.Join(", ", (IEnumerable<string>)values);
        }
    }

    private string? HeaderOrNull(string name) => Headers.GetValueOrDefault(name);
}
