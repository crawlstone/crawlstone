using NuGet.Versioning;

namespace Versions;

/// <summary>The image tags a version gets, and whether GitHub lists its release as the latest.</summary>
record ReleasePlan(SemanticVersion Version, IReadOnlyList<string> ImageTags, bool IsLatest = false)
{
    /// <summary>
    /// A prerelease moves no other tag, and an older version moves neither <c>latest</c> nor a newer one's <c>1.2</c>.
    /// </summary>
    public static ReleasePlan For(SemanticVersion version, IReadOnlyCollection<SemanticVersion> stableVersions)
    {
        var full = version.ToNormalizedString();
        if (version.IsPrerelease) return new(version, [full]);

        var minor = $"{version.Major}.{version.Minor}";
        if (version == stableVersions.Max()) return new(version, [full, minor, "latest"], IsLatest: true);

        var newestOfMinor = stableVersions
            .Where(x => x.Major == version.Major && x.Minor == version.Minor)
            .Max();

        return version == newestOfMinor
            ? new(version, [full, minor])
            : new(version, [full]);
    }
}
