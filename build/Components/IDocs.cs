using Fallout.Common;
using Fallout.Common.IO;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.Npm;
using NuGet.Versioning;
using Tools;
using Versions;
using static Fallout.Common.Tools.Npm.NpmTasks;

namespace Components;

interface IDocs : IHasVersion
{
    const string SiteFolder = "artifacts/docs";

    AbsolutePath Site => RootDirectory / SiteFolder;

    Target Docs => _ => _
        .Description("Builds the docs of every version: the newest at the root, each older one under its tag")
        .Executes(() =>
        {
            var versions = DocumentedVersions;
            Assert.NotEmpty(versions, "No version is tagged, so there are no docs to build");

            var newest = versions[0];
            var older = versions.Skip(1);
            Site.CreateOrCleanDirectory();

            BuildDocs(newest, versions).Copy(Site, ExistsPolicy.MergeAndOverwrite);

            foreach (var version in older)
            {
                BuildDocs(version, versions).Copy(Site / version.Tag);
            }
        });

    private AbsolutePath BuildDocs(SemanticVersion version, IReadOnlyList<SemanticVersion> versions)
    {
        var docs = CheckOutDocs(version);
        var tags = versions.Select(x => x.Tag);

        NpmCi(_ => _.SetProcessWorkingDirectory(docs));

        NpmRun(_ => _
            .SetCommand("build")
            .SetProcessWorkingDirectory(docs)
            .SetProcessEnvironmentVariable("DOCS_VERSION", version.Tag)
            .SetProcessEnvironmentVariable("DOCS_VERSIONS", string.Join(' ', tags)));

        return docs / "doc_build";
    }

    // The whole version, because the docs read files outside their folder, as deploy/.
    private AbsolutePath CheckOutDocs(SemanticVersion version)
    {
        var folder = (TemporaryDirectory / "docs" / version.Tag).CreateOrCleanDirectory();
        var archive = folder / "docs.zip";

        GitCommands.GitArchive(_ => _
            .SetProcessWorkingDirectory(RootDirectory)
            .SetOutputFile(archive)
            .SetRevision(version.Tag));

        archive.UnZipTo(folder);
        return folder / "docs";
    }
}
