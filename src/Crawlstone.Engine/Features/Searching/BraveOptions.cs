using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Searching;

/// <summary>
/// Settings of the Brave provider.
/// </summary>
public sealed class BraveOptions
{
    public const string Section = "Brave";

    /// <summary>
    /// The key of the Brave search API.
    /// Empty does without it.
    /// </summary>
    public string ApiKey { get; set; } = "";
}

public sealed class BraveOptionsValidator : SettingsValidator<BraveOptions>
{
    public BraveOptionsValidator() : base(BraveOptions.Section) => RuleFor(options => options.ApiKey).HeaderKey();
}
