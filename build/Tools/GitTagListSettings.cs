using Fallout.Common.Tooling;

namespace Tools;

[Command(Type = typeof(GitCommands), Command = nameof(GitCommands.GitTagList), Arguments = "tag --list")]
class GitTagListSettings : ToolOptions;
