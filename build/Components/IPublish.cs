using System.Text.RegularExpressions;
using Fallout.Common;
using Fallout.Common.CI.GitHubActions;
using Fallout.Common.Git;
using Fallout.Common.IO;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.Docker;
using Tools;
using Versions;
using Workflows;
using static Fallout.Common.Tools.Docker.DockerTasks;

namespace Components;

interface IPublish : IImage
{
    [GitRepository]
    GitRepository GitRepository => TryGetValue(() => GitRepository);

    // The release comes last, so with one the version is out and a second run must not replace its image
    Target Publish => _ => _
        .Description("Publishes the image and the GitHub release of a version, on GitHub only")
        .DependsOn(CheckInstall)
        .Requires(() => Host is GitHubActions)
        .OnlyWhenStatic(() => !GitRepository.HasRelease(Version))
        .Executes(async () =>
        {
            var plan = ReleasePlan.For(Version, StableVersions);
            PushImage(plan.ImageTags);
            await GitRepository.CreateReleaseAsync(plan, WriteInstaller());
        });

    Target PublishDocs => _ => _
        .Description("Starts the docs workflow for a version that is out, on GitHub only")
        .DependsOn(Publish)
        .Requires(() => Host is GitHubActions)
        .OnlyWhenDynamic(() => DocumentedVersions.Contains(Version))
        .Executes(() => GitRepository.StartWorkflowAsync(DocsWorkflowAttribute.File, Version));

    private static void PushImage(IReadOnlyList<string> tags)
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

    // The installer of a release installs that version
    private AbsolutePath WriteInstaller()
    {
        var script = (RootDirectory / "deploy" / "install.sh").ReadAllText();
        var versionLine = $"version=${{CRAWLSTONE_VERSION:-{Version.ToNormalizedString()}}}";
        var installer = TemporaryDirectory / "install.sh";

        return installer.WriteAllText(Regex.Replace(script, "^version=.*", _ => versionLine, RegexOptions.Multiline));
    }
}
