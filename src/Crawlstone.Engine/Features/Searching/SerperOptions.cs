using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Searching;

/// <summary>
/// Settings of the Serper provider.
/// </summary>
public sealed class SerperOptions
{
    public const string Section = "Serper";

    /// <summary>
    /// The key of the Serper search API.
    /// Empty does without it.
    /// </summary>
    public string ApiKey { get; set; } = "";
}

public sealed class SerperOptionsValidator : SettingsValidator<SerperOptions>
{
    public SerperOptionsValidator() : base(SerperOptions.Section) => RuleFor(options => options.ApiKey).HeaderKey();
}
