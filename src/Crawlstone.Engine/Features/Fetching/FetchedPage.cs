using System.Text;

namespace Crawlstone.Engine.Features.Fetching;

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

    /// <summary>Whether a rendered page still waited for its script when its time to settle was over.</summary>
    public bool IsUnfinished { get; init; }
}
