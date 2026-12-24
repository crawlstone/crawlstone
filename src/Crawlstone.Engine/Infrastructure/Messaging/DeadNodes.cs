using System.Collections.Concurrent;
using Wolverine;
using Wolverine.Runtime;
using Wolverine.Runtime.Agents;

namespace Crawlstone.Engine.Infrastructure.Messaging;

/// <summary>
/// Frees the messages of a Crawlstone that was killed on this machine, so that its jobs go on at once. Wolverine alone
/// waits more than a minute, since it can only guess from missing heartbeats; that stays as it is for any node without
/// proof.
/// </summary>
internal sealed partial class DeadNodes(
    NodeFiles files, IWolverineRuntime runtime, TimeProvider time, ILogger<DeadNodes> logger)
    : BackgroundService, IHostedLifecycleService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    // A stop must not wait for a database that is away
    private static readonly TimeSpan LongestLook = TimeSpan.FromSeconds(2);

    // Out of the collector's reach, which would let go of the lock while handlers of a cut-off stop still work
    private static readonly ConcurrentBag<NodeFile> Held = [];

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

        using var timer = new PeriodicTimer(Interval, time);

        do
        {
            try
            {
                await LookAsync(stoppingToken);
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

            if (_own is null)
                LogOff();
            else
                Held.Add(_own);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogFailed(exception);
        }
    }

    /// <summary>One round: whoever died since the last one is forgotten, and its messages are free.</summary>
    public async Task LookAsync(CancellationToken cancellationToken)
    {
        // Where the own lock proves nothing, neither does another
        if (_own is null) return;

        files.RemoveUnfinished();

        foreach (var file in files.TakeLeftBehind())
        {
            // Without the deletion the file stays for the next round
            using (file)
            {
                await ReleaseAsync(file.NodeId, cancellationToken);
                file.Delete();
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

    // Only once the database knows nothing of this node: else the file is what tells the next start of its messages
    public async Task StoppedAsync(CancellationToken cancellationToken)
    {
        if (_own is null) return;

        using var limit = new CancellationTokenSource(LongestLook, TimeProvider.System);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, cancellationToken);

        try
        {
            var nodes = await runtime.Storage.Nodes.LoadAllNodesAsync(ending.Token);
            if (nodes.All(node => node.NodeId != _own.NodeId)) _own.Delete();
        }
        catch (Exception exception)
        {
            // A stop in order stays one, whatever became of the database or the folder
            LogKept(exception);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The node {Number} ended without a word, its messages are free for others")]
    private partial void LogReleased(int number);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The messages of a Crawlstone that was killed may wait until Wolverine gives it up")]
    private partial void LogFailed(Exception exception);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The file of this node stays, the next start frees what it left")]
    private partial void LogKept(Exception exception);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "The folder for temporary files knows no locks, so jobs wait over a minute "
            + "after Crawlstone was killed")]
    private partial void LogOff();
}
