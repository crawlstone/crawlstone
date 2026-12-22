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
            ["documents.maxPages"] = "parsers"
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

    /// <summary>A refusal of the scraper in the caller's own words.</summary>
    public static FlintException Translate(FlintException refusal)
    {
        var error = refusal.Error;
        if (error.Details is not { } details) return refusal;

        var translated = error with
        {
            Message = Translate(error.Message),
            Details = details.ToDictionary(
                field => Names.GetValueOrDefault(field.Key, field.Key),
                field => field.Value.Select(Translate).ToArray())
        };

        return new FlintException(translated, refusal);
    }

    /// <summary>A name the caller sent, short enough to send back.</summary>
    public static string Quote(string name) =>
        name.Length > MaxQuoted
            ? $"`{name[..MaxQuoted]}…`"
            : $"`{name}`";

    private static string Translate(string message) =>
        message.Replace("`waitForMs`", "`waitFor`", StringComparison.Ordinal);
}
