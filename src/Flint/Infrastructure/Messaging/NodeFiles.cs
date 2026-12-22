using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Npgsql;

namespace Flint.Infrastructure.Messaging;

/// <summary>
/// A file per node of Wolverine on this machine, which its process holds locked. The system lets go of the lock when
/// the process is gone, however it ended, and never before: not while it is paused, nor for anything that becomes of
/// the network or the database. So whoever gets the lock has the proof that nobody works for that node any more.
/// </summary>
internal class NodeFiles(string folder, TimeProvider time)
{
    private const string Suffix = ".node";

    // Of a file that isn't locked yet
    private const string Unfinished = ".new";

    private static readonly TimeSpan LongestStart = TimeSpan.FromMinutes(1);

    /// <summary>Beside those of other Flints on this machine that work on another database.</summary>
    public static NodeFiles For(NpgsqlDataSource database, TimeProvider time)
    {
        var target = new NpgsqlConnectionStringBuilder(database.ConnectionString);
        var name = Encoding.UTF8.GetBytes($"{target.Host}:{target.Port}/{target.Database}");
        var hash = Convert.ToHexStringLower(SHA256.HashData(name));

        return new NodeFiles(Path.Combine(Path.GetTempPath(), "flint-nodes", hash[..16]), time);
    }

    /// <summary>
    /// Locks the file of this process, whose holder must not let go of it before the process ends. Null where a lock
    /// keeps nobody out, as on some network drives: there nothing can be proven.
    /// </summary>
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

    /// <summary>The files whose processes are gone, each locked until it is disposed.</summary>
    public IEnumerable<NodeFile> TakeLeftBehind()
    {
        foreach (var path in FilesWith(Suffix))
        {
            if (!Guid.TryParse(Path.GetFileNameWithoutExtension(path), CultureInfo.InvariantCulture, out var nodeId))
                continue;

            if (TryLock(path) is { } locked) yield return new NodeFile(nodeId, path, locked);
        }
    }

    /// <summary>Deletes what is left of processes that ended before they had their file.</summary>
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
