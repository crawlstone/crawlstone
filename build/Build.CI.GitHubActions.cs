using Fallout.Common.CI.GitHubActions;
using Fallout.Common.CI.GitHubActions.Configuration;
using Fallout.Common.IO;

// Each attribute writes .github/workflows/<name>.yml when the build runs locally. Never edit those files by hand
[GitHubActions(
    ReleaseWorkflow,
    GitHubActionsImage.Ubuntu2404,
    OnPushTags = ["v[0-9]+.[0-9]+.[0-9]+*"],
    InvokedTargets = [nameof(Publish), nameof(PublishDocs)],
    WritePermissions =
    [
        GitHubActionsPermissions.Contents,
        GitHubActionsPermissions.Packages,
        GitHubActionsPermissions.Actions
    ],
    EnableGitHubToken = true,
    FetchDepth = 0,
    CheckoutWith = ["persist-credentials: false"],
    CacheKeyFiles = [])]
[GitHubActions(
    DocsWorkflow,
    GitHubActionsImage.UbuntuLatest,
    On = [GitHubActionsTrigger.WorkflowDispatch],
    InvokedTargets = [nameof(Docs)],
    ReadPermissions = [GitHubActionsPermissions.Contents],
    WritePermissions = [GitHubActionsPermissions.Pages, GitHubActionsPermissions.IdToken],
    EnvironmentName = "github-pages",
    EnvironmentUrl = "${{ steps.deploy.outputs.page_url }}",
    ConcurrencyGroup = "pages",
    FetchDepth = 0,
    CheckoutWith = ["persist-credentials: false"],
    CacheKeyFiles = [])]
partial class Build : IConfigureGitHubActions
{
    const string ReleaseWorkflow = "release";
    const string DocsWorkflow = "docs";

    void IConfigureGitHubActions.ConfigureSteps(GitHubActionsStepPipeline pipeline)
    {
        if (pipeline.WorkflowName == ReleaseWorkflow) AddReleaseSteps(pipeline);
        if (pipeline.WorkflowName == DocsWorkflow) AddDocsSteps(pipeline);
    }

    static void AddReleaseSteps(GitHubActionsStepPipeline pipeline)
    {
        var allowSandbox = new GitHubActionsCustomStep
        {
            Name = "Allow Chrome its sandbox, which Ubuntu refuses",
            Run = ["sudo sysctl -w kernel.apparmor_restrict_unprivileged_userns=0"]
        };

        pipeline.Insert(GitHubActionsStepPosition.PreRun, allowSandbox);
    }

    void AddDocsSteps(GitHubActionsStepPipeline pipeline)
    {
        var nodeVersion = new Dictionary<string, string>
        {
            ["node-version"] = "22"
        };

        var setupNode = new GitHubActionsCustomStep
        {
            Uses = "actions/setup-node@v7",
            With = nodeVersion
        };

        var site = new Dictionary<string, string>
        {
            ["path"] = RootDirectory.GetUnixRelativePathTo(DocsSite)
        };

        var upload = new GitHubActionsCustomStep
        {
            Uses = "actions/upload-pages-artifact@v5",
            With = site
        };

        var deploy = new GitHubActionsCustomStep
        {
            Id = "deploy",
            Uses = "actions/deploy-pages@v5"
        };

        pipeline.Insert(GitHubActionsStepPosition.PreRun, setupNode);
        pipeline.Insert(GitHubActionsStepPosition.PostRun, [upload, deploy]);
    }
}
