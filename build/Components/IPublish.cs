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

    [Parameter("The Docker Hub account that pushes the image")]
    string? DockerhubUsername => TryGetValue(() => DockerhubUsername);

    [Secret]
    [Parameter("Its access token, which may read and write")]
    string? DockerhubToken => TryGetValue(() => DockerhubToken);

    // The release comes last, so with one the version is out and a second run must not replace its image
    Target Publish => _ => _
        .Description("Publishes the image and the GitHub release of a version, on GitHub only")
        .DependsOn(CheckInstall)
        .Requires(() => Host is GitHubActions)
        .Requires(() => DockerhubUsername)
        .Requires(() => DockerhubToken)
        .OnlyWhenStatic(() => !GitRepository.HasRelease(Version))
        .Executes(async () =>
        {
            var plan = ReleasePlan.For(Version, StableVersions);

            SignIn(Registry, GitHubActions.Instance.Actor, GitHubActions.Instance.Token);
            SignIn(DockerHub, DockerhubUsername, DockerhubToken);
            PushImage(ImageName, plan.ImageTags);
            PushImage(DockerHubImageName, plan.ImageTags);
            await GitRepository.CreateReleaseAsync(plan, WriteInstaller());
        });

    Target PublishDocs => _ => _
        .Description("Starts the docs workflow for a version that is out, on GitHub only")
        .DependsOn(Publish)
        .Requires(() => Host is GitHubActions)
        .OnlyWhenDynamic(() => DocumentedVersions.Contains(Version))
        .Executes(() => GitRepository.StartWorkflowAsync(DocsWorkflowAttribute.File, Version));

    private static void SignIn(string registry, string? username, string? password) =>
        DockerLogin(_ => _
            .SetServer(registry)
            .SetUsername(username)
            .SetPassword(password));

    private static void PushImage(string name, IReadOnlyList<string> tags)
    {
        foreach (var tag in tags)
        {
            var image = $"{name}:{tag}";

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
