using Flint.Infrastructure.Messaging;

namespace Flint.Tests.Infrastructure.Messaging;

public sealed class NodeFilesTests : UnitTestBase, IDisposable
{
    private static readonly Guid Node = new("4f1f0f43-6f5f-4c55-9d86-3b7c0c6c0a11");

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("flint-nodes-");

    private NodeFiles Files => new(_folder.FullName);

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
    public void Given_A_Taken_File_Its_End_Deletes_It()
    {
        // Arrange
        File.WriteAllText(PathOfNode, "");
        var taken = Files.TakeLeftBehind().Single();

        // Act
        taken.Dispose();

        // Assert
        File.Exists(PathOfNode).Should().BeFalse();
    }

    [Fact]
    public void Given_A_Taken_File_That_Is_Left_It_Can_Be_Taken_Again()
    {
        // Arrange
        File.WriteAllText(PathOfNode, "");
        var taken = Files.TakeLeftBehind().Single();

        // Act
        taken.Leave();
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

    public void Dispose() => _folder.Delete(recursive: true);
}
