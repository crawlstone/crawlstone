using Components;
using Fallout.Common.CI.GitHubActions;
using Fallout.Common.CI.GitHubActions.Configuration;

namespace Workflows;

/// <summary>A pushed version tag publishes that version.</summary>
class ReleaseWorkflowAttribute : WorkflowAttribute
{
    public ReleaseWorkflowAttribute() : base("release", GitHubActionsImage.Ubuntu2404)
    {
        OnPushTags = ["v[0-9]+.[0-9]+.[0-9]+*"];
        InvokedTargets =
        [
            nameof(IPublish.Publish),
            nameof(IPublish.PublishDocs),
            nameof(IPublish.PublishOverview)
        ];

        EnableGitHubToken = true;
        ImportSecrets = [nameof(IPublish.DockerhubUsername), nameof(IPublish.DockerhubToken)];
        WritePermissions =
        [
            GitHubActionsPermissions.Contents,
            GitHubActionsPermissions.Packages,
            GitHubActionsPermissions.Actions
        ];
    }

    protected override IReadOnlyList<GitHubActionsStep> StepsBefore =>
    [
        Step.Run("sudo sysctl -w kernel.apparmor_restrict_unprivileged_userns=0")
            .WithName("Allow Chrome its sandbox, which Ubuntu refuses")
    ];
}
