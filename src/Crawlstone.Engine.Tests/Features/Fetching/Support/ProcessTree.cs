using System.Diagnostics;
using System.Globalization;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// The processes this test run has started, read from Linux
public static class ProcessTree
{
    public static IReadOnlySet<int> Descendants() => DescendantsOf(Environment.ProcessId);

    public static IReadOnlySet<int> DescendantsOf(int ancestor)
    {
        var parents = Directory
            .EnumerateDirectories("/proc")
            .Select(path => int.TryParse(Path.GetFileName(path), CultureInfo.InvariantCulture, out var id) ? id : 0)
            .Where(id => id > 0)
            .ToDictionary(id => id, ParentOf);

        return parents.Keys
            .Where(IsDescendant)
            .ToHashSet();

        bool IsDescendant(int id)
        {
            while (parents.TryGetValue(id, out var parent) && parent != 0)
            {
                if (parent == ancestor) return true;
                id = parent;
            }

            return false;
        }
    }

    // One of Chrome's processes that hold a page
    public static bool IsTab(int id) => File.ReadAllText($"/proc/{id}/cmdline").Contains("--type=renderer");

    public static async Task WaitForEndAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            using var process = Process.GetProcessById(id);
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (ArgumentException)
        {
            // It has ended already
        }
    }

    // The name stands in parentheses and may hold spaces; the state and the parent follow it
    private static int ParentOf(int id)
    {
        try
        {
            var status = File.ReadAllText($"/proc/{id}/stat");
            var fields = status[(status.LastIndexOf(')') + 2)..].Split(' ');

            return int.Parse(fields[1], CultureInfo.InvariantCulture);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }
}
