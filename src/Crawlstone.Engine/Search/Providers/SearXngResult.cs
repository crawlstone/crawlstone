using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Search.Providers;

internal sealed record SearXngResult
{
    private const string BingNews = "bing news";

    private const string Separator = " | ";

    [JsonPropertyName("url")]
    public string? Url { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("content")]
    public string? Content { get; init; }

    [JsonPropertyName("engine")]
    public string? Engine { get; init; }

    // All that found the page, `engine` among them
    [JsonPropertyName("engines")]
    public JsonElement? Engines { get; init; }

    [JsonPropertyName("publishedDate")]
    public string? PublishedDate { get; init; }

    // The date in the engine's words, such as `il y a 2 jours`; an engine may put anything here and in `metadata`
    [JsonPropertyName("pubdate")]
    public JsonElement? DateInWords { get; init; }

    [JsonPropertyName("metadata")]
    public JsonElement? Metadata { get; init; }

    [JsonPropertyName("img_src")]
    public string? ImageSource { get; init; }

    [JsonPropertyName("thumbnail")]
    public string? Thumbnail { get; init; }

    // Such as `1500×1000` or `1231x720`
    [JsonPropertyName("resolution")]
    public string? Resolution { get; init; }

    [JsonIgnore]
    public IEnumerable<string> FoundBy
    {
        get
        {
            if (Engine is { } first) yield return first;
            if (Engines is not { ValueKind: JsonValueKind.Array } all) yield break;

            foreach (var engine in all.EnumerateArray())
            {
                if (engine.ValueKind is JsonValueKind.String) yield return engine.GetString()!;
            }
        }
    }

    // When the page came out: a date, else the engine's own words for it
    [JsonIgnore]
    public string? Date => PublishedDate ?? TextOf(DateInWords) ?? BingDate;

    // `3 days ago | Fox News`. Without a digit it is the paper alone, and other engines write other things there
    private string? BingDate =>
        Engine is BingNews
        && TextOf(Metadata)?.Split(Separator) is [var date, _, ..]
        && date.Any(char.IsDigit)
            ? date
            : null;

    private static string? TextOf(JsonElement? value) =>
        value is { ValueKind: JsonValueKind.String } text && ProviderText.Of(text) is { Length: > 0 } words
            ? words
            : null;
}
