namespace Crawlstone.Engine.Features.Extraction.Models;

/// <summary>What tells one client from another.</summary>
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
