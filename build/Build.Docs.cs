using Fallout.Common;
using Fallout.Common.IO;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.Npm;
using static Fallout.Common.Tools.Git.GitTasks;
using static Fallout.Common.Tools.Npm.NpmTasks;

partial class Build
{
    AbsolutePath DocsSite => RootDirectory / "artifacts" / "docs";

    Target Docs => _ => _
        .Description("Builds the docs of every version: the newest at the root, each older one under its tag")
        .Executes(() =>
        {
            var tags = StableVersions
                .Select(x => $"v{x.ToNormalizedString()}")
                .ToList();

            Assert.NotEmpty(tags, "No version is tagged, so there are no docs to build");
            DocsSite.CreateOrCleanDirectory();

            foreach (var tag in tags)
            {
                var target = tag == tags[0] ? DocsSite : DocsSite / tag;
                var pages = BuildDocs(tag, tags);
                pages.Copy(target, ExistsPolicy.MergeAndOverwrite);
            }
        });

    static AbsolutePath BuildDocs(string tag, IReadOnlyList<string> tags)
    {
        var source = (TemporaryDirectory / "docs" / tag).CreateOrCleanDirectory();
        var archive = source / "docs.zip";
        var docs = source / "docs";

        Git($"archive --output {archive} {tag} docs", RootDirectory);
        archive.UnZipTo(source);

        NpmCi(_ => _.SetProcessWorkingDirectory(docs));

        NpmRun(_ => _
            .SetCommand("build")
            .SetProcessWorkingDirectory(docs)
            .SetProcessEnvironmentVariable("DOCS_VERSION", tag)
            .SetProcessEnvironmentVariable("DOCS_VERSIONS", string.Join(' ', tags)));

        return docs / "doc_build";
    }
}
