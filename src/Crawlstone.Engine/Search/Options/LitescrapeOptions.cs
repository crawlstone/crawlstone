using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Search.Options;

/// <summary>
/// Settings of the Litescrape provider.
/// </summary>
public sealed class LitescrapeOptions
{
    public const string Section = "Litescrape";

    /// <summary>
    /// The key of the Litescrape API.
    /// Empty does without it.
    /// </summary>
    public string ApiKey { get; set; } = "";
}

public sealed class LitescrapeOptionsValidator : SettingsValidator<LitescrapeOptions>
{
    public LitescrapeOptionsValidator() : base(LitescrapeOptions.Section) =>
        RuleFor(options => options.ApiKey).HeaderKey();
}
