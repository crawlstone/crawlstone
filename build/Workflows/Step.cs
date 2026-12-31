using Fallout.Common.CI.GitHubActions.Configuration;

namespace Workflows;

/// <summary>Builds the steps a workflow has besides Fallout's own.</summary>
static class Step
{
    public static GitHubActionsCustomStep Use(string action) => new()
    {
        Uses = action
    };

    public static GitHubActionsCustomStep Run(string command) => new()
    {
        Run = [command]
    };

    extension(GitHubActionsCustomStep step)
    {
        public GitHubActionsCustomStep WithId(string id)
        {
            step.Id = id;
            return step;
        }

        public GitHubActionsCustomStep WithName(string name)
        {
            step.Name = name;
            return step;
        }

        public GitHubActionsCustomStep WithInput(string key, string value)
        {
            step.With[key] = value;
            return step;
        }

        public GitHubActionsCustomStep WithSecret(string variable, string secret)
        {
            step.Env[variable] = $"${{{{ secrets.{secret} }}}}";
            return step;
        }

        public GitHubActionsCustomStep ContinuingOnError()
        {
            step.ContinueOnError = true;
            return step;
        }
    }
}
