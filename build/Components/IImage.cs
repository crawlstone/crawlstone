using Fallout.Common;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.Docker;
using static Fallout.Common.Tools.Docker.DockerTasks;

namespace Components;

interface IImage : IHasVersion
{
    const string Registry = "ghcr.io";
    const string ImageName = $"{Registry}/crawlstone/crawlstone";

    const string DockerHub = "docker.io";
    const string DockerHubRepository = "crawlstone/crawlstone";
    const string DockerHubImageName = $"{DockerHub}/{DockerHubRepository}";

    // The one scripts/qa/install.sh installs
    const string CheckedImage = $"{ImageName}:0.0.0-check";

    [LocalPath("scripts/qa/install.sh")]
    Tool InstallCheck => TryGetValue(() => InstallCheck);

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
}
