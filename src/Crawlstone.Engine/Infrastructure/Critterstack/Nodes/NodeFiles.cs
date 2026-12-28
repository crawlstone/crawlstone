using System.Globalization;

namespace Crawlstone.Engine.Infrastructure.Critterstack.Nodes;

// The system drops a node file's lock only once its process is gone, so getting the lock proves the node is dead
internal class NodeFiles(string folder, TimeProvider time)
{
    private const string Suffix = ".node";

    // Of a file that isn't locked yet
    private const string Unfinished = ".new";

    private static readonly TimeSpan LongestStart = TimeSpan.FromMinutes(1);

    // Hold it until the process ends. Null where a lock keeps nobody out, as on some network drives
    public virtual NodeFile? Hold(Guid nodeId)
    {
        Directory.CreateDirectory(folder);
        var path = PathOf(nodeId);

        // Under another name until it is locked, or it would look like that of a dead node for a moment
        var unfinished = path + Unfinished;
        var locked = Lock(unfinished, FileMode.CreateNew);

        try
        {
            if (KeepsOthersOut(unfinished))
            {
                File.Move(unfinished, path);
                return new NodeFile(nodeId, path, locked);
            }

            File.Delete(unfinished);
        }
        catch
        {
            locked.Dispose();
            throw;
        }

        locked.Dispose();
        return null;
    }

    // The files whose processes are gone, each locked until it is disposed
    public IEnumerable<NodeFile> TakeLeftBehind()
    {
        foreach (var path in FilesWith(Suffix))
        {
            if (!Guid.TryParse(Path.GetFileNameWithoutExtension(path), CultureInfo.InvariantCulture, out var nodeId))
                continue;

            if (TryLock(path) is { } locked) yield return new NodeFile(nodeId, path, locked);
        }
    }

    // Deletes what is left of processes that ended before they had their file
    public void RemoveUnfinished()
    {
        var latest = time.GetUtcNow().UtcDateTime - LongestStart;

        foreach (var path in FilesWith(Suffix + Unfinished))
        {
            // One that is just being made isn't locked for a moment
            if (File.GetLastWriteTimeUtc(path) > latest) continue;

            using var locked = TryLock(path);
            if (locked is not null) File.Delete(path);
        }
    }

    private IEnumerable<string> FilesWith(string suffix) =>
        Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "*" + suffix)
            : [];

    private static bool KeepsOthersOut(string path)
    {
        using var second = TryLock(path);
        return second is null;
    }

    private string PathOf(Guid nodeId) => Path.Combine(folder, nodeId.ToString("N") + Suffix);

    private static FileStream? TryLock(string path)
    {
        try
        {
            var locked = Lock(path, FileMode.Open);
            if (File.Exists(path)) return locked;

            // Deleted between the two: the lock is on a file that no longer stands for any node
            locked.Dispose();
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Its process lives, or it is gone already
            return null;
        }
    }

    // On Linux that is `flock`, exclusively and without waiting
    private static FileStream Lock(string path, FileMode mode) =>
        new(path, mode, FileAccess.ReadWrite, FileShare.None);
}
