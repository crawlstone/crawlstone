using Fallout.Common;
using Fallout.Common.CI.GitHubActions;
using Fallout.Common.Tooling;
using NuGet.Versioning;
using Tools;
using Versions;

namespace Components;

interface IHasVersion : IFalloutBuild
{
    [Parameter("The version tag to release, such as v1.2.0. On GitHub it is the tag that was pushed")]
    string? Tag => TryGetValue(() => Tag) ?? GitHubActions.Instance?.RefName;

    SemanticVersion Version => VersionTag.Parse(Tag);

    /// <summary>Every tagged version but the prereleases, the newest first.</summary>
    IReadOnlyList<SemanticVersion> StableVersions => [.. TaggedVersions.Where(x => !x.IsPrerelease)];

    /// <summary>The stable versions, or the prereleases as long as there is no stable one.</summary>
    IReadOnlyList<SemanticVersion> DocumentedVersions =>
        StableVersions is { Count: > 0 } stable
            ? stable
            : TaggedVersions;

    private IReadOnlyList<SemanticVersion> TaggedVersions =>
    [
        .. GitCommands
            .GitTagList(_ => _
                .SetProcessWorkingDirectory(RootDirectory)
                .DisableProcessOutputLogging())
            .Select(x => VersionTag.TryParse(x.Text))
            .OfType<SemanticVersion>()
            .OrderDescending()
    ];
}
