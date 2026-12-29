using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Firecrawl.Account;

/// <summary>
/// The requests of the calling key in the last 24 hours, the newest first.
/// </summary>
/// <param name="Data">The requests of this part.</param>
/// <param name="Cursor">Asks for the part after this one, <c>null</c> at the end.</param>
public sealed record CompatActivities(
    IReadOnlyList<CompatActivity> Data,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Cursor)
{
    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;

    /// <summary>
    /// Whether another part follows.
    /// </summary>
    [JsonPropertyName("has_more")]
    public bool HasMore => Cursor is not null;
}
