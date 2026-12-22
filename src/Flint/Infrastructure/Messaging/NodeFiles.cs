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
internal sealed class NodeFiles(string folder)
{
    private const string Suffix = ".node";

    /// <summary>Beside those of other Flints on this machine that work on another database.</summary>
    public static NodeFiles For(NpgsqlDataSource database)
    {
        var target = new NpgsqlConnectionStringBuilder(database.ConnectionString);
        var name = Encoding.UTF8.GetBytes($"{target.Host}:{target.Port}/{target.Database}");
        var hash = Convert.ToHexStringLower(SHA256.HashData(name));

        return new NodeFiles(Path.Combine(Path.GetTempPath(), "flint-nodes", hash[..16]));
    }

    /// <summary>
    /// Locks the file of this process until the result is disposed. Null where a lock keeps nobody out, as on some
    /// network drives: there nothing can be proven.
    /// </summary>
    public NodeFile? Hold(Guid nodeId)
    {
        Directory.CreateDirectory(folder);
        var path = PathOf(nodeId);

        // Under another name until it is locked, or it would look like that of a dead node for a moment
        var unlocked = path + ".new";
        var file = new NodeFile(nodeId, path, Lock(unlocked, FileMode.CreateNew));

        if (TryLock(unlocked) is { } second)
        {
            second.Dispose();
            file.Dispose();
            File.Delete(unlocked);
            return null;
        }

        File.Move(unlocked, path);
        return file;
    }

    /// <summary>The files whose processes are gone, each locked until it is disposed, which deletes it.</summary>
    public IEnumerable<NodeFile> TakeLeftBehind()
    {
        if (!Directory.Exists(folder)) yield break;

        foreach (var path in Directory.EnumerateFiles(folder, "*" + Suffix))
        {
            if (!Guid.TryParse(Path.GetFileNameWithoutExtension(path), CultureInfo.InvariantCulture, out var nodeId))
                continue;

            if (TryLock(path) is { } stream) yield return new NodeFile(nodeId, path, stream);
        }
    }

    private string PathOf(Guid nodeId) => Path.Combine(folder, nodeId.ToString("N") + Suffix);

    private static FileStream? TryLock(string path)
    {
        try
        {
            return Lock(path, FileMode.Open);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Its process lives, or it was deleted just now
            return null;
        }
    }

    // On Linux that is `flock`, exclusively and without waiting
    private static FileStream Lock(string path, FileMode mode) =>
        new(path, mode, FileAccess.ReadWrite, FileShare.None);
}
