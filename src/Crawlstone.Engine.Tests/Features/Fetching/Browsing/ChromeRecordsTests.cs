using System.Text.Json;
using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Tests.Features.Fetching.Support;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

public sealed class ChromeRecordsTests : UnitTestBase, IDisposable
{
    private const string ProfilePrefix = "playwright_chromiumdev_profile-";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("crawlstone-records-");

    private readonly List<DirectoryInfo> _profiles = [];

    private StubbornRecords Records => field ??= new StubbornRecords(_folder.FullName);

    [Fact]
    public void Given_A_Profile_That_Can_Not_Be_Deleted_All_Others_Are_And_The_Next_Start_Tries_It_Again()
    {
        // Arrange
        for (var id = 1; id <= 5; id++)
        {
            LeaveBehind(id);
        }

        Records.Kept = _profiles[2].FullName;

        // Act
        Records.KillLeftBehind();
        var left = Left();
        Records.Kept = null;
        Records.KillLeftBehind();

        // Assert
        left.Should().Equal(_profiles[2].FullName);
        Left().Should().BeEmpty();
        _folder.GetFiles().Should().BeEmpty();
    }

    [Fact]
    public void Given_An_Ended_Chrome_Whose_Profile_Can_Not_Be_Deleted_Its_Note_Stays()
    {
        // Arrange
        var profile = Directory.CreateTempSubdirectory(ProfilePrefix);
        _profiles.Add(profile);
        Records.Kept = profile.FullName;
        Records.Add(Ended(1), profile.FullName);

        // Act
        Records.Remove(Ended(1), profile.FullName);

        // Assert
        _folder.GetFiles().Should().ContainSingle();
    }

    private IReadOnlyList<string> Left() =>
        [.. _profiles.Select(profile => profile.FullName).Where(Directory.Exists)];

    private void LeaveBehind(int id)
    {
        var profile = Directory.CreateTempSubdirectory(ProfilePrefix);
        var record = new ChromeRecord(Ended(id), Ended(id), profile.FullName);
        File.WriteAllText(
            Path.Combine(_folder.FullName, $"{id}.json"), JsonSerializer.Serialize(record));

        _profiles.Add(profile);
    }

    private static ProcessIdentity Ended(int id) =>
        ProcessIdentity.Current with
        {
            Id = id,
            StartedAt = DateTimeOffset.UnixEpoch
        };

    public void Dispose()
    {
        _folder.Delete(recursive: true);
        foreach (var path in Left())
        {
            Directory.Delete(path);
        }
    }
}
