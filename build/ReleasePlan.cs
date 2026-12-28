using NuGet.Versioning;

/// <summary>The image tags a version gets, and how GitHub lists its release.</summary>
record ReleasePlan(IReadOnlyList<string> ImageTags, string ReleaseOption)
{
    /// <summary>
    /// A prerelease moves no other tag, and an older version moves neither <c>latest</c> nor a newer one's <c>1.2</c>.
    /// </summary>
    public static ReleasePlan For(SemanticVersion version, IReadOnlyCollection<SemanticVersion> stableVersions)
    {
        var full = version.ToNormalizedString();
        if (version.IsPrerelease) return new([full], "--prerelease");

        var minor = $"{version.Major}.{version.Minor}";
        if (version == stableVersions.Max()) return new([full, minor, "latest"], "--latest");

        var newestOfMinor = stableVersions
            .Where(x => x.Major == version.Major && x.Minor == version.Minor)
            .Max();

        return version == newestOfMinor
            ? new([full, minor], "--latest=false")
            : new([full], "--latest=false");
    }
}
