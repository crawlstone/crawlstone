using Crawlstone.Engine.Features.Scraping.Requests;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>The `url` of a request.</summary>
internal static class CompatUrls
{
    private const string Field = "url";

    public static Uri Of(string? sent)
    {
        if (string.IsNullOrWhiteSpace(sent)) throw CompatRefusals.Of(Field, $"`{Field}` is required.");

        return Uri.TryCreate(sent, UriKind.RelativeOrAbsolute, out var url)
            ? TargetUrl.Complete(url)
            : throw CompatRefusals.Of(Field, "The URL is not a web address.");
    }
}
