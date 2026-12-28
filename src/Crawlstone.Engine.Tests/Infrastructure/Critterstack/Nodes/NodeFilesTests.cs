using Crawlstone.Engine.Infrastructure.Critterstack.Nodes;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Infrastructure.Critterstack.Nodes;

public sealed class NodeFilesTests : UnitTestBase, IDisposable
{
    private static readonly Guid Node = new("4f1f0f43-6f5f-4c55-9d86-3b7c0c6c0a11");

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("crawlstone-nodes-");

    private readonly FakeTimeProvider _clock = new(DateTimeOffset.UnixEpoch.AddYears(60));

    private NodeFiles Files => new(_folder.FullName, _clock);

    private string PathOfNode => Path.Combine(_folder.FullName, $"{Node:N}.node");

    [Fact]
    public void Given_A_Held_File_Nobody_Takes_It()
    {
        // Arrange
        using var held = Files.Hold(Node);

        // Act
        var left = Files.TakeLeftBehind().ToList();

        // Assert
        held.Should().NotBeNull();
        left.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_File_Without_A_Process_One_Taker_Gets_It()
    {
        // Arrange
        File.WriteAllText(PathOfNode, "");

        // Act
        using var first = Files.TakeLeftBehind().Single();
        var second = Files.TakeLeftBehind().ToList();

        // Assert
        first.NodeId.Should().Be(Node);
        second.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Taken_File_Its_Deletion_Leaves_Nothing_To_Take()
    {
        // Arrange
        File.WriteAllText(PathOfNode, "");
        var taken = Files.TakeLeftBehind().Single();

        // Act
        taken.Delete();

        // Assert
        File.Exists(PathOfNode).Should().BeFalse();
        Files.TakeLeftBehind().Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Taken_File_That_Is_Not_Deleted_It_Can_Be_Taken_Again()
    {
        // Arrange
        File.WriteAllText(PathOfNode, "");
        var taken = Files.TakeLeftBehind().Single();

        // Act
        taken.Dispose();
        using var again = Files.TakeLeftBehind().Single();

        // Assert
        again.NodeId.Should().Be(Node);
    }

    [Fact]
    public void Given_Other_Files_In_The_Folder_They_Prove_Nothing()
    {
        // Arrange
        File.WriteAllText(Path.Combine(_folder.FullName, "notes.node"), "");
        File.WriteAllText($"{PathOfNode}.new", "");

        // Act
        var left = Files.TakeLeftBehind().ToList();

        // Assert
        left.Should().BeEmpty();
    }

    [Fact]
    public void Given_Files_That_Were_Never_Finished_Only_The_Unlocked_Ones_Older_Than_A_Minute_Go()
    {
        // Arrange
        var old = WriteUnfinished("old", TimeSpan.FromSeconds(61));
        var recent = WriteUnfinished("recent", TimeSpan.FromSeconds(59));
        var held = WriteUnfinished("held", TimeSpan.FromSeconds(61));
        using var locked = new FileStream(held, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        // Act
        Files.RemoveUnfinished();

        // Assert
        File.Exists(old).Should().BeFalse();
        File.Exists(recent).Should().BeTrue();
        File.Exists(held).Should().BeTrue();
    }

    private string WriteUnfinished(string name, TimeSpan age)
    {
        var path = Path.Combine(_folder.FullName, $"{name}.node.new");
        File.WriteAllText(path, "");
        File.SetLastWriteTimeUtc(path, _clock.GetUtcNow().UtcDateTime - age);

        return path;
    }

    public void Dispose() => _folder.Delete(recursive: true);
}
