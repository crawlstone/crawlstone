using NuGet.Versioning;

namespace Versions;

/// <summary>The Git tag that names a version, such as <c>v1.2.0</c>.</summary>
static class VersionTag
{
    public static SemanticVersion Parse(string? tag) =>
        TryParse(tag) ?? throw new InvalidOperationException($"{tag} is no version tag such as v1.2.0");

    public static SemanticVersion? TryParse(string? tag)
    {
        if (!SemanticVersion.TryParse(tag?.TrimStart('v') ?? "", out var version)) return null;

        // Build metadata fits no Docker tag, and `v01.2.0` would be a second name of `v1.2.0`
        return tag == version.Tag
            ? version
            : null;
    }

    extension(SemanticVersion version)
    {
        public string Tag => $"v{version.ToNormalizedString()}";
    }
}
