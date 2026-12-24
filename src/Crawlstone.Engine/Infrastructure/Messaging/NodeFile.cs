namespace Crawlstone.Engine.Infrastructure.Messaging;

/// <summary>The locked file of one node. Its lock goes with this, the file itself only when it is deleted.</summary>
internal sealed class NodeFile(Guid nodeId, string path, FileStream locked) : IDisposable
{
    public Guid NodeId { get; } = nodeId;

    // While it is locked, so nobody takes it in between
    public void Delete()
    {
        File.Delete(path);
        locked.Dispose();
    }

    public void Dispose() => locked.Dispose();
}
