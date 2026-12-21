using System.Text;

namespace Flint.Features.Fetching;

/// <summary>What a rung brought back. For a rendered page `Body` is the serialized DOM in UTF-8.</summary>
public sealed record FetchedPage(
    Uri RequestedUrl,
    Uri FinalUrl,
    int StatusCode,
    string? ContentType,
    IReadOnlyDictionary<string, string> Headers,
    byte[] Body,
    Encoding? DeclaredEncoding,
    bool IsRendered,
    CapturedImage? Screenshot,
    ActionResults? Actions)
{
    /// <summary>What the caller should know about the page, such as a screenshot that was cut off.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
