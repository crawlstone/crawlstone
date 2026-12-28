using System.Text.RegularExpressions;
using Fallout.Common;
using Fallout.Common.CI.GitHubActions;
using Fallout.Common.IO;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.Docker;
using NuGet.Versioning;
using static Fallout.Common.Tools.Docker.DockerTasks;
using static Fallout.Common.Tools.Git.GitTasks;

partial class Build
{
    const string Registry = "ghcr.io";
    const string ImageName = $"{Registry}/crawlstone/crawlstone";

    // The one scripts/qa/install.sh installs
    const string CheckedImage = $"{ImageName}:0.0.0-check";

    [Parameter("The version tag to release, such as v1.2.0. On GitHub it is the tag that was pushed")]
    readonly string? Tag = GitHubActions.Instance?.RefName;

    [LocalPath("scripts/qa/install.sh")]
    readonly Tool InstallCheck;

    [PathVariable]
    readonly Tool Gh;

    SemanticVersion Version =>
        ParseTag(Tag) ?? throw new InvalidOperationException($"{Tag} is no version tag such as v1.2.0");

    // The newest first
    static IReadOnlyList<SemanticVersion> StableVersions =>
    [
        .. Git("tag --list", RootDirectory, logOutput: false)
            .Select(x => ParseTag(x.Text))
            .OfType<SemanticVersion>()
            .Where(x => !x.IsPrerelease)
            .OrderDescending()
    ];

    Target Image => _ => _
        .Description("Builds the production image")
        .Executes(() =>
        {
            var version = Tag is null ? "0.0.0-dev" : Version.ToNormalizedString();

            DockerBuild(_ => _
                .SetPath(RootDirectory)
                .SetFile(RootDirectory / "deploy" / "Dockerfile")
                .SetBuildArg($"VERSION={version}")
                .SetLabel($"org.opencontainers.image.version={version}")
                .SetTag(CheckedImage));
        });

    Target CheckInstall => _ => _
        .Description("Installs the image as on a server, which needs the ports 80, 443 and 18080")
        .DependsOn(Image)
        .Executes(() => InstallCheck(""));

    // The release comes last, so with one the version is out and a second run must not replace its image
    Target Publish => _ => _
        .Description("Publishes the image and the GitHub release of a version, on GitHub only")
        .DependsOn(CheckInstall)
        .Requires(() => Host is GitHubActions)
        .OnlyWhenStatic(() => !IsReleased())
        .Executes(() =>
        {
            var plan = ReleasePlan.For(Version, StableVersions);
            PushImage(plan.ImageTags);
            CreateRelease(plan.ReleaseOption);
        });

    Target PublishDocs => _ => _
        .Description("Starts the docs workflow for a version that is out, on GitHub only")
        .DependsOn(Publish)
        .Requires(() => Host is GitHubActions)
        .OnlyWhenDynamic(() => !Version.IsPrerelease)
        .Executes(() => Gh($"workflow run {DocsWorkflow}.yml --ref {Tag}"));

    static SemanticVersion? ParseTag(string? tag)
    {
        if (!SemanticVersion.TryParse(tag?.TrimStart('v') ?? "", out var version)) return null;

        // Build metadata fits no Docker tag, and `v01.2.0` would be a second name of `v1.2.0`
        return tag == $"v{version.ToNormalizedString()}"
            ? version
            : null;
    }

    bool IsReleased()
    {
        var isReleased = false;
        Gh($"release view {Tag}", logOutput: false, exitHandler: x => isReleased = x.ExitCode == 0);

        return isReleased;
    }

    static void PushImage(IReadOnlyList<string> tags)
    {
        DockerLogin(_ => _
            .SetServer(Registry)
            .SetUsername(GitHubActions.Instance.Actor)
            .SetPassword(GitHubActions.Instance.Token));

        foreach (var tag in tags)
        {
            var image = $"{ImageName}:{tag}";

            DockerTag(_ => _
                .SetSourceImage(CheckedImage)
                .SetTargetImage(image));

            DockerPush(_ => _.SetName(image));
        }
    }

    void CreateRelease(string option)
    {
        var script = (RootDirectory / "deploy" / "install.sh").ReadAllText();
        var versionLine = $"version=${{CRAWLSTONE_VERSION:-{Version.ToNormalizedString()}}}";
        var installer = TemporaryDirectory / "install.sh";

        installer.WriteAllText(Regex.Replace(script, "^version=.*", _ => versionLine, RegexOptions.Multiline));
        Gh($"release create {Tag} {installer} --verify-tag --generate-notes {option}");
    }
}
