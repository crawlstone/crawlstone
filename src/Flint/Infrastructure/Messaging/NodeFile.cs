namespace Flint.Infrastructure.Messaging;

/// <summary>The locked file of one node, which goes with this.</summary>
internal sealed class NodeFile(Guid nodeId, string path, FileStream locked) : IDisposable
{
    public Guid NodeId { get; } = nodeId;

    /// <summary>Lets go of the lock and leaves the file, for another try.</summary>
    public void Leave() => locked.Dispose();

    public void Dispose()
    {
        // While it is locked, so nobody takes it in between
        if (locked.CanRead) File.Delete(path);
        locked.Dispose();
    }
}
