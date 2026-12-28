using Crawlstone.Engine.Infrastructure.Critterstack.Nodes;
using Crawlstone.Engine.Tests.Infrastructure.Critterstack.Nodes.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Wolverine.Runtime.Agents;

namespace Crawlstone.Engine.Tests.Infrastructure.Critterstack.Nodes;

// What `DeadNodes` takes for a proof, and what a stop leaves for the next start
public sealed class NodeProofTests : UnitTestBase, IDisposable
{
    private static readonly Guid Other = new("4f1f0f43-6f5f-4c55-9d86-3b7c0c6c0a11");

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("crawlstone-nodes-");

    private readonly ScriptedNodes _nodes = ScriptedNodes.New();

    private NodeFiles Files => new(_folder.FullName, TimeProvider.System);

    private Guid Own => _nodes.Options.UniqueNodeId;

    [Fact]
    public async Task Given_A_Node_Of_This_Machine_Without_A_Process_It_Is_Given_Up()
    {
        // Arrange
        using var dead = await StartAsync(Files);
        LeaveBehind(Environment.MachineName);

        // Act
        await dead.LookAsync(Ct);

        // Assert
        _nodes.Deleted.Should().Equal(Other);
        File.Exists(PathOf(Other)).Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Node_Of_Another_Machine_It_Is_Not_Given_Up()
    {
        // Arrange
        using var dead = await StartAsync(Files);
        LeaveBehind("another-machine");

        // Act
        await dead.LookAsync(Ct);

        // Assert
        _nodes.Deleted.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Database_That_Is_Away_The_File_Stays_For_The_Next_Round()
    {
        // Arrange
        using var dead = await StartAsync(Files);
        LeaveBehind(Environment.MachineName);
        _nodes.IsAway = true;

        // Act
        await FluentActions
            .Awaiting(() => dead.LookAsync(Ct))
            .Should()
            .ThrowAsync<IOException>();

        var isLeft = File.Exists(PathOf(Other));
        _nodes.IsAway = false;
        await dead.LookAsync(Ct);

        // Assert
        isLeft.Should().BeTrue();
        _nodes.Deleted.Should().Equal(Other);
    }

    [Fact]
    public async Task Given_No_Lock_Of_Its_Own_It_Gives_Nobody_Up()
    {
        // Arrange
        using var dead = await StartAsync(new LocklessFiles(_folder.FullName));
        LeaveBehind(Environment.MachineName);

        // Act
        await dead.LookAsync(Ct);

        // Assert
        _nodes.Deleted.Should().BeEmpty();
        File.Exists(PathOf(Other)).Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Stop_That_Wolverine_Recorded_The_Own_File_Goes()
    {
        // Arrange
        using var dead = await StartAsync(Files);

        // Act
        await dead.StoppedAsync(Ct);

        // Assert
        File.Exists(PathOf(Own)).Should().BeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Node_That_May_Still_Be_Recorded_Its_File_Stays_Locked_Beyond_The_Stop(bool isAway)
    {
        // Arrange
        var dead = await StartAsync(Files);
        _nodes.Nodes.Add(NodeOf(Own, Environment.MachineName));
        _nodes.IsAway = isAway;

        // Act
        await dead.StoppedAsync(Ct);
        dead.Dispose();

        // Assert
        File.Exists(PathOf(Own)).Should().BeTrue();
        Files.TakeLeftBehind().Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Folder_That_Is_Gone_The_Stop_Is_One_In_Order()
    {
        // Arrange
        var dead = await StartAsync(Files);
        _folder.Delete(recursive: true);

        // Act
        var stop = async () =>
        {
            await dead.StoppedAsync(Ct);
            dead.Dispose();
        };

        // Assert
        await stop.Should().NotThrowAsync();
    }

    private async Task<DeadNodes> StartAsync(NodeFiles files)
    {
        var dead = new DeadNodes(files, _nodes.Runtime, TimeProvider.System, NullLogger<DeadNodes>.Instance);
        await dead.StartingAsync(Ct);

        return dead;
    }

    private void LeaveBehind(string machine)
    {
        _nodes.Nodes.Add(NodeOf(Other, machine));
        File.WriteAllText(PathOf(Other), "");
    }

    private static WolverineNode NodeOf(Guid id, string machine) =>
        new()
        {
            NodeId = id,
            Description = machine
        };

    private string PathOf(Guid node) => Path.Combine(_folder.FullName, $"{node:N}.node");

    public void Dispose()
    {
        _folder.Refresh();
        if (_folder.Exists) _folder.Delete(recursive: true);
    }

    private sealed class LocklessFiles(string folder) : NodeFiles(folder, TimeProvider.System)
    {
        public override NodeFile? Hold(Guid nodeId) => null;
    }
}
