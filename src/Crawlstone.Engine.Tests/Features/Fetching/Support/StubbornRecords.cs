using Crawlstone.Engine.Features.Fetching.Browsing;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// Fails to delete one profile, as on a disk that lost its rights to it; the tests run as root, who may delete all
internal sealed class StubbornRecords(string folder)
    : ChromeRecords(folder, NullLogger<ChromeRecords>.Instance)
{
    public string? Kept { get; set; }

    protected override void DeleteProfile(DirectoryInfo profile)
    {
        if (profile.FullName == Kept) throw new UnauthorizedAccessException("Access to the path is denied.");

        base.DeleteProfile(profile);
    }
}
