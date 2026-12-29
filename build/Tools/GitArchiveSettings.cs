using Fallout.Common.Tooling;

namespace Tools;

[Command(Type = typeof(GitCommands), Command = nameof(GitCommands.GitArchive), Arguments = "archive")]
class GitArchiveSettings : ToolOptions
{
    [Argument(Format = "--output={value}")]
    public string OutputFile => Get<string>(() => OutputFile);

    [Argument(Format = "{value}", Position = -1)]
    public string Revision => Get<string>(() => Revision);
}

static class GitArchiveSettingsExtensions
{
    extension(GitArchiveSettings settings)
    {
        public GitArchiveSettings SetOutputFile(string file) =>
            settings.Modify(x => x.Set(() => settings.OutputFile, file));

        public GitArchiveSettings SetRevision(string revision) =>
            settings.Modify(x => x.Set(() => settings.Revision, revision));
    }
}
