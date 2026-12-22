using System.Text.RegularExpressions;
using Flint.Features.Scraping;
using Flint.Features.Scraping.Requests;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Jobs.Requests;

/// <summary>What crawls and batches may ask for alike; the refusal names the field.</summary>
internal static partial class JobRules
{
    private static readonly Uri AnyPage = new("https://example.org/");

    public static void Check(int? concurrency, JobWebhook? webhook, ScrapeOptions options)
    {
        if (concurrency < 1) throw JobRefusals.Of("concurrency", "At least one page must run at a time.");

        // Nothing delivers them yet, and nobody should wait for one in vain
        if (webhook is not null)
            throw new FlintException(new FlintError(ErrorCode.Unprocessable, "Webhooks are not available yet."));

        Check(options);
    }

    /// <summary>Postgres takes no null character, wherever in the request it stands.</summary>
    public static void EnsureStorable(string json)
    {
        if (NullCharacter().IsMatch(json))
            throw new FlintException(new FlintError(ErrorCode.InvalidRequest, "The request holds a null character."));
    }

    // Once before the start, or every page would fail for the same reason
    private static void Check(ScrapeOptions options)
    {
        var request = options.For(AnyPage);

        try
        {
            ScrapeRequestRules.Check(request);
            BrowserOutputs.EnsureNone(request);
            ModelFormats.EnsureOthers(request.Formats);
        }
        catch (FlintException exception) when (exception.Error.Details is { } details)
        {
            var error = exception.Error with
            {
                Details = details.ToDictionary(field => $"scrape.{field.Key}", field => field.Value)
            };

            throw new FlintException(error);
        }
    }

    // An escaped backslash before the `u0000` makes it plain text
    [GeneratedRegex(@"(?<!\\)(\\\\)*\\u0000")]
    private static partial Regex NullCharacter();
}
