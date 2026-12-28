using Fallout.Common.Tooling;
using Fallout.Common.Tools.Git;

namespace Tools;

/// <summary>Fluent wrappers for the Git commands of the build, since Fallout takes those only as text.</summary>
class GitCommands : GitTasks
{
    public static IReadOnlyCollection<Output> GitTagList(Configure<GitTagListSettings> configurator) =>
        new GitCommands().Run(configurator(new()));

    public static IReadOnlyCollection<Output> GitArchive(Configure<GitArchiveSettings> configurator) =>
        new GitCommands().Run(configurator(new()));
}
