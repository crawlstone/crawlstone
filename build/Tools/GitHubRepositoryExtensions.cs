using Fallout.Common.Git;
using Fallout.Common.IO;
using Fallout.Common.Tools.GitHub;
using NuGet.Versioning;
using Octokit;
using Versions;

namespace Tools;

/// <summary>What a release does on GitHub, through the client Fallout signs in with <c>GITHUB_TOKEN</c>.</summary>
static class GitHubRepositoryExtensions
{
    static IGitHubClient GitHub => GitHubTasks.GitHubClient;

    static IReleasesClient Releases => GitHub.Repository.Release;

    extension(GitRepository repository)
    {
        string Owner => repository.GetGitHubOwner();

        string Name => repository.GetGitHubName();

        /// <summary>Whether the version is out. A draft isn't, and any answer but "not found" throws.</summary>
        public bool HasRelease(SemanticVersion version)
        {
            try
            {
                Releases.Get(repository.Owner, repository.Name, version.Tag).GetAwaiter().GetResult();
                return true;
            }
            catch (NotFoundException)
            {
                return false;
            }
        }

        /// <summary>Publishes the release once its file is up, so a failure leaves at most a draft.</summary>
        public async Task CreateReleaseAsync(ReleasePlan plan, AbsolutePath file)
        {
            // GitHub would tag the default branch itself if the tag were gone
            await GitHub.Git.Reference.Get(repository.Owner, repository.Name, $"tags/{plan.Version.Tag}");

            var draft = new NewRelease(plan.Version.Tag)
            {
                Draft = true,
                GenerateReleaseNotes = true,
                Prerelease = plan.Version.IsPrerelease
            };

            var release = await Releases.Create(repository.Owner, repository.Name, draft);
            await UploadAsync(release, file);
            await repository.PublishAsync(release, plan.IsLatest);
        }

        public Task StartWorkflowAsync(string file, SemanticVersion version)
        {
            var dispatch = new CreateWorkflowDispatch(version.Tag);
            return GitHub.Actions.Workflows.CreateDispatch(repository.Owner, repository.Name, file, dispatch);
        }

        async Task PublishAsync(Release release, bool isLatest)
        {
            var published = new ReleaseUpdate
            {
                Draft = false,
                MakeLatest = isLatest ? MakeLatestQualifier.True : MakeLatestQualifier.False
            };

            await Releases.Edit(repository.Owner, repository.Name, release.Id, published);
        }
    }

    static async Task UploadAsync(Release release, AbsolutePath file)
    {
        await using var content = File.OpenRead(file);

        var asset = new ReleaseAssetUpload
        {
            RawData = content,
            FileName = file.Name,
            ContentType = "application/x-sh"
        };

        await Releases.UploadAsset(release, asset);
    }
}
