using Flint.Infrastructure.Errors;

namespace Flint.Features.Compat.Requests;

/// <summary>Refusals of a `/v2` request, which name a field as the caller sent it.</summary>
internal static class CompatRefusals
{
    private const int MaxQuoted = 60;

    // The scraper's names of the fields that can break one of its rules
    private static readonly Dictionary<string, string> Names =
        new(StringComparer.Ordinal)
        {
            ["content.include"] = "includeTags",
            ["content.exclude"] = "excludeTags",
            ["browser.waitForMs"] = "waitFor",
            ["browser.waitForSelector"] = "waitFor",
            ["browser.actions"] = "actions",
            ["request.headers"] = "headers",
            ["request.timeoutMs"] = "timeout",
            ["request.country"] = "location.country",
            ["request.languages"] = "location.languages",
            ["cache.maxAgeMs"] = "maxAge",
            ["cache.minAgeMs"] = "minAge",
            ["documents.maxPages"] = "parsers",
            // And those of a search
            ["timeRange"] = "tbs",
            ["timeoutMs"] = "timeout",
            ["scrape.browser.actions"] = "scrapeOptions.actions",
            ["scrape.request.headers"] = "scrapeOptions.headers"
        };

    public static FlintException Of(string message, Exception? inner = null) =>
        new(new FlintError(ErrorCode.InvalidRequest, message), inner);

    public static FlintException Of(string field, string message, Exception? inner = null)
    {
        var details = new Dictionary<string, string[]>
        {
            [field] = [message]
        };

        var error = new FlintError(ErrorCode.InvalidRequest, message)
        {
            Details = details
        };

        return new FlintException(error, inner);
    }

    /// <summary>What the caller calls a field of the scraper.</summary>
    public static string NameOf(string field) => Names.GetValueOrDefault(field, field);

    /// <summary>A refusal of the scraper in the caller's own words.</summary>
    public static FlintException Translate(FlintException refusal)
    {
        var error = refusal.Error;
        if (error.Details is not { } details) return refusal;

        var translated = error with
        {
            Message = Translate(error.Message),
            Details = details.ToDictionary(
                field => NameOf(field.Key),
                field => field.Value.Select(Translate).ToArray())
        };

        return new FlintException(translated, refusal);
    }

    /// <summary>Runs a step whose refusals name Flint's fields.</summary>
    public static async Task<T> Translated<T>(Func<Task<T>> step)
    {
        try
        {
            return await step();
        }
        catch (FlintException refusal) when (refusal.Error.Details is not null)
        {
            throw Translate(refusal);
        }
    }

    /// <summary>Runs a step whose refusals name fields as if they were at the top of the request.</summary>
    public static async Task<T> Within<T>(string parent, Func<Task<T>> step)
    {
        try
        {
            return await Translated(step);
        }
        catch (FlintException translated) when (translated.Error.Details is not null)
        {
            var error = translated.Error with
            {
                Details = translated.Error.Details.ToDictionary(field => $"{parent}.{field.Key}", field => field.Value)
            };
            throw new FlintException(error, translated);
        }
    }

    /// <summary>A name the caller sent, short enough to send back.</summary>
    public static string Quote(string name) =>
        name.Length > MaxQuoted
            ? $"`{name[..MaxQuoted]}…`"
            : $"`{name}`";

    private static string Translate(string message) =>
        message.Replace("`waitForMs`", "`waitFor`", StringComparison.Ordinal);
}
