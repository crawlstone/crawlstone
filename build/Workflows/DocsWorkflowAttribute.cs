using Components;
using Fallout.Common.CI.GitHubActions;
using Fallout.Common.CI.GitHubActions.Configuration;

namespace Workflows;

/// <summary>Puts the docs of every version on GitHub Pages, started by a release or by hand.</summary>
class DocsWorkflowAttribute : WorkflowAttribute
{
    public const string File = $"{WorkflowName}.yml";

    const string WorkflowName = "docs";

    public DocsWorkflowAttribute() : base(WorkflowName, GitHubActionsImage.UbuntuLatest)
    {
        On = [GitHubActionsTrigger.WorkflowDispatch];
        InvokedTargets = [nameof(IDocs.Docs)];
        ConcurrencyGroup = "pages";

        EnvironmentName = "github-pages";
        EnvironmentUrl = "${{ steps.deploy.outputs.page_url }}";

        ReadPermissions = [GitHubActionsPermissions.Contents];
        WritePermissions = [GitHubActionsPermissions.Pages, GitHubActionsPermissions.IdToken];
    }

    protected override IReadOnlyList<GitHubActionsStep> StepsBefore =>
    [
        Step.Use("actions/setup-node@v7")
            .WithInput("node-version", "22")
    ];

    protected override IReadOnlyList<GitHubActionsStep> StepsAfter =>
    [
        IndexNowStep(nameof(IIndexNow.CompareDocs)),
        Step.Use("actions/upload-pages-artifact@v5")
            .WithInput("path", IDocs.SiteFolder),
        Step.Use("actions/deploy-pages@v5")
            .WithId("deploy"),
        IndexNowStep(nameof(IIndexNow.SubmitDocs))
    ];

    // The docs go online even when a search engine can't be told
    private static GitHubActionsStep IndexNowStep(string target) =>
        Step.Run($"dotnet fallout {target}")
            .WithName($"Run: {target}")
            .WithSecret(nameof(IIndexNow.IndexNowKey), "INDEX_NOW_KEY")
            .ContinuingOnError();
}
