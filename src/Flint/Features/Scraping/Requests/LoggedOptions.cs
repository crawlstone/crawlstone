using System.Text.Json;
using Flint.Features.Fetching;
using Flint.Infrastructure.Json;

namespace Flint.Features.Scraping.Requests;

/// <summary>The options of a request as the request log keeps them: to try it again, but without its secrets.</summary>
internal static class LoggedOptions
{
    private const string Redacted = "redacted";

    public static string Of(ScrapeRequest request)
    {
        var transport = request.Request with
        {
            Headers = request.Request.Headers.Keys.ToDictionary(name => name, _ => Redacted)
        };

        var browser = request.Browser with
        {
            Actions = [.. request.Browser.Actions.Select(WithoutSecrets)]
        };

        // As the base type, which has no URL: that one is a field of the record
        ScrapeOptions options = request with
        {
            Browser = browser,
            Request = transport
        };

        return JsonSerializer.Serialize(options, FlintJson.Options);
    }

    // What is typed into a page or run in it can be a password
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
            _ => action
        };
}
