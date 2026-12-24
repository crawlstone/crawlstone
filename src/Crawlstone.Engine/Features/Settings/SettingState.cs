using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// A setting as the dashboard shows it. A secret has neither `Value` nor `Default`, only whether it `IsSet`. A change
/// sends back the `Version` it was based on.
/// </summary>
public sealed record SettingState(SettingDefinition Definition, int Version)
{
    // In force on this instance
    public string? Value { get; init; }

    // The bootstrap value a reset goes back to
    public string? Default { get; init; }

    // Whether a reset leaves a value in force; the one thing that is told of a secret's default
    public bool HasDefault { get; init; }

    public bool IsSet { get; init; }

    public bool IsOverridden { get; init; }

    public SettingProblem? Problem { get; init; }

    public DateTimeOffset? ChangedAt { get; init; }

    public string? ChangedBy { get; init; }
}
