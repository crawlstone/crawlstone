using System.Text.Json;

namespace Crawlstone.Engine.Firecrawl.Jobs;

/// <summary>
/// The options a language model makes of a prompt, without a crawl.
/// </summary>
/// <param name="Data">The start address and the options the prompt asks for.</param>
public sealed record CompatParamsPreview(IReadOnlyDictionary<string, JsonElement> Data)
{
    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;

    /// <summary>
    /// That Firecrawl has given this endpoint up.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; } =
        ["Firecrawl has deprecated this endpoint. Send the `prompt` to `/v2/crawl` instead."];

    /// <summary>
    /// The address that takes its place.
    /// </summary>
    public string Replacement => CompatJobRoutes.Crawls;
}
