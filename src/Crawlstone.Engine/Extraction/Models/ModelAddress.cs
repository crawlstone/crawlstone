using Crawlstone.Engine.Extraction.Options;

namespace Crawlstone.Engine.Extraction.Models;

// What tells one client from another
internal sealed record ModelAddress(
    Uri BaseUrl,
    string ApiKey,
    string Model
)
{
    public static ModelAddress Of(LlmOptions options) =>
        new(
            BaseUrl: new Uri(options.BaseUrl.Trim()),
            ApiKey: options.ApiKey.Trim(),
            Model: options.Model.Trim()
        );

    // A record writes every member, and this one ends up in messages
    public override string ToString() => $"{Model} at {BaseUrl.Host}";
}
