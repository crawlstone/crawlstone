namespace Crawlstone.Tests.Infrastructure.Critterstack.Nodes.Support;

// A node holds its file locked for as long as its process is there, so what can be locked was left behind
public static class NodeLocks
{
    public static IEnumerable<FileStream> TakeLeftBehind(string folder)
    {
        foreach (var path in Directory.EnumerateFiles(folder, "*.node"))
        {
            if (TryLock(path) is { } locked) yield return locked;
        }
    }

    private static FileStream? TryLock(string path)
    {
        try
        {
            return new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            return null;
        }
    }
}
