using System.Text.Json;
using System.Text.RegularExpressions;
using Crawlstone.Engine.Features.Extraction;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Features.Scraping.Requests;

/// <summary>
/// The options of a request as the request log keeps them: to try it again, but without its secrets. They are written
/// before anybody has checked them, so a whole header line may stand in the place of its name, of a country or of a
/// name in a schema.
/// </summary>
internal static partial class LoggedOptions
{
    private const string Redacted = "redacted";

    public static string Of(ScrapeRequest request)
    {
        // Two whole lines can begin with the same name
        var headers = request.Request.Headers.Keys
            .Select(HeaderRules.Quoted)
            .Distinct()
            .ToDictionary(name => name, _ => Redacted);

        var transport = request.Request with
        {
            Headers = headers,
            Country = LocaleRules.IsCountry(request.Request.Country) ? request.Request.Country : Redacted,
            Languages = [.. request.Request.Languages.Select(KeptLanguage)]
        };

        var browser = request.Browser with
        {
            Actions = [.. request.Browser.Actions.Select(WithoutSecrets)]
        };

        // As the base type, which has no URL: that one is a field of the record
        ScrapeOptions options = request with
        {
            Browser = browser,
            Request = transport,
            Formats = [.. request.Formats.Select(WithoutRefusedSchema)]
        };

        return JsonSerializer.Serialize(options, CrawlstoneJson.Options);
    }

    private static string KeptLanguage(string language) => LocaleRules.IsLanguage(language) ? language : Redacted;

    // One that is taken is kept whole, as the page is read by it
    private static FormatRequest WithoutRefusedSchema(FormatRequest format) =>
        format is JsonFormat { Schema: { } schema } json && IsRefused(schema)
            ? json with
            {
                Schema = JsonSerializer.SerializeToElement(Redacted)
            }
            : format;

    private static bool IsRefused(JsonElement schema) =>
        JsonQueryRules.ProblemOf(new JsonQuery(schema, Prompt: null)) is not null;

    // What is typed into a page, key by key too, or run in it can be a password
    private static PageAction WithoutSecrets(PageAction action) =>
        action switch
        {
            TypeAction type => type with
            {
                Text = Redacted
            },
            ScriptAction script => script with
            {
                Source = Redacted
            },
            PressAction { Key: { } key } press when !KeyName().IsMatch(key) => press with
            {
                Key = Redacted
            },
            _ => action
        };

    // One that has a name, or a letter or digit held together with Control, Alt or Meta
    [GeneratedRegex(
        @"^((Shift|Control|Alt|Meta|ControlOrMeta)\+)*"
        + @"(Enter|NumpadEnter|Tab|Escape|Backspace|Delete|Insert|Home|End|PageUp|PageDown|Space"
        + @"|Arrow(Up|Down|Left|Right)|F\d{1,2}|(?<=(Control|Alt|Meta)\+(Shift\+)?)\w)\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex KeyName();
}
