using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Firecrawl.Account;

/// <summary>
/// A request of the calling key.
/// </summary>
/// <param name="Id">The id of the job for a crawl or a batch, otherwise that of the request.</param>
/// <param name="Endpoint">What was asked for, as <c>batch_scrape</c>.</param>
/// <param name="CreatedAt">When the request began.</param>
/// <param name="Target">The address or the query, <c>null</c> for a batch and when it could not be read.</param>
public sealed record CompatActivity(
    Guid Id,
    string Endpoint,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Target)
{
    /// <summary>
    /// The version of the API, always the one this answer belongs to.
    /// </summary>
    [JsonPropertyName("api_version")]
    public string ApiVersion => "v2";
}
