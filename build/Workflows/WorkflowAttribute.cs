using Fallout.Common.CI.GitHubActions;
using Fallout.Common.CI.GitHubActions.Configuration;
using Fallout.Common.Execution;

namespace Workflows;

/// <summary>A generated workflow that can run steps of its own around its targets.</summary>
abstract class WorkflowAttribute : GitHubActionsAttribute
{
    protected WorkflowAttribute(string name, GitHubActionsImage image) : base(name, image)
    {
        // The targets read every version tag
        FetchDepth = 0;

        CheckoutWith = ["persist-credentials: false"];
        CacheKeyFiles = [];
    }

    protected virtual IReadOnlyList<GitHubActionsStep> StepsBefore => [];

    protected virtual IReadOnlyList<GitHubActionsStep> StepsAfter => [];

    protected override GitHubActionsJob GetJobs(
        GitHubActionsImage image, IReadOnlyCollection<ExecutableTarget> relevantTargets)
    {
        var job = base.GetJobs(image, relevantTargets);
        job.Steps = [.. job.Steps.SelectMany(WithStepsAround)];
        return job;
    }

    IReadOnlyList<GitHubActionsStep> WithStepsAround(GitHubActionsStep step) =>
        step is GitHubActionsRunStep
            ? [.. StepsBefore, step, .. StepsAfter]
            : [step];
}
