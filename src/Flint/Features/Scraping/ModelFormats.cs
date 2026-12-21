using Flint.Infrastructure.Errors;

namespace Flint.Features.Scraping;

/// <summary>The formats a language model writes. There is none yet, so each of them fails.</summary>
internal static class ModelFormats
{
    private const string NoModel = "No language model is set up.";

    /// <summary>Fails when nothing else is asked for, since then there would be no result.</summary>
    public static void EnsureOthers(IReadOnlyList<FormatRequest> formats)
    {
        if (!formats.All(IsOfModel)) return;

        throw new FlintException(new FlintError(ErrorCode.LlmUnavailable, NoModel)
        {
            NotConfigured = true
        });
    }

    public static IEnumerable<string> WarningsOf(IReadOnlyList<FormatRequest> formats) =>
        formats
            .Where(IsOfModel)
            .Select(format => $"There is no `{(format is JsonFormat ? "json" : "summary")}`: {NoModel}");

    private static bool IsOfModel(FormatRequest format) => format is JsonFormat or SummaryFormat;
}
