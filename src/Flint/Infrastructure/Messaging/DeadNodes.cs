using Wolverine;
using Wolverine.Runtime;
using Wolverine.Runtime.Agents;

namespace Flint.Infrastructure.Messaging;

/// <summary>
/// Frees the messages of a Flint that was killed on this machine, so that its jobs go on at once. Wolverine alone waits
/// more than a minute, since it can only guess from missing heartbeats; that stays as it is for any node without proof.
/// </summary>
internal sealed partial class DeadNodes(
    NodeFiles files, IWolverineRuntime runtime, TimeProvider time, ILogger<DeadNodes> logger)
    : BackgroundService, IHostedLifecycleService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private NodeFile? _own;

    // A single node takes over all messages at its start anyway
    private bool IsNeeded => runtime.Options.Durability.Mode is DurabilityMode.Balanced;

    // Before Wolverine tells others of this node
    public Task StartingAsync(CancellationToken cancellationToken)
    {
        if (IsNeeded) Hold();

        return Task.CompletedTask;
    }

    // Wolverine has its tables and its number by now
    public Task StartedAsync(CancellationToken cancellationToken)
    {
        _started.TrySetResult();
        return Task.CompletedTask;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _started.Task.WaitAsync(stoppingToken);

        // Where the own lock proves nothing, neither does another
        if (_own is null) return;

        using var timer = new PeriodicTimer(Interval, time);

        do
        {
            try
            {
                await ReleaseAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogFailed(exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private void Hold()
    {
        try
        {
            _own = files.Hold(runtime.Options.UniqueNodeId);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogFailed(exception);
        }
    }

    private async Task ReleaseAsync(CancellationToken cancellationToken)
    {
        foreach (var file in files.TakeLeftBehind())
        {
            try
            {
                await ReleaseAsync(file.NodeId, cancellationToken);
                file.Dispose();
            }
            finally
            {
                // Does nothing once the file is gone
                file.Leave();
            }
        }
    }

    private async Task ReleaseAsync(Guid nodeId, CancellationToken cancellationToken)
    {
        var nodes = await runtime.Storage.Nodes.LoadAllNodesAsync(cancellationToken);
        var dead = nodes.FirstOrDefault(node => node.NodeId == nodeId);

        // It ended in order, Wolverine was faster, or the folder is shared with a machine whose locks don't reach here
        if (dead is null || dead.Description != Environment.MachineName) return;

        // What Wolverine does with a node it gives up: forgets it and sets its messages free
        await runtime.Storage.Nodes.DeleteAsync(dead.NodeId, dead.AssignedNodeNumber);
        LogReleased(dead.AssignedNodeNumber);

        // Or nobody looks for free messages until the next round, up to ten seconds away
        await runtime.Agents.KickstartHealthDetectionAsync();
    }

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // The container does it once every service has stopped, and with them the last message
    public override void Dispose()
    {
        _own?.Dispose();
        base.Dispose();
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The node {Number} ended without a word, its messages are free for others")]
    private partial void LogReleased(int number);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The messages of a Flint that was killed may wait until Wolverine gives it up")]
    private partial void LogFailed(Exception exception);
}
