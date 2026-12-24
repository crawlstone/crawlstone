using System.ComponentModel;
using System.Diagnostics;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>A process by its id and start, since the system gives an id to another one later.</summary>
internal sealed record ProcessIdentity(int Id, DateTimeOffset StartedAt)
{
    // Two readings of one start differ by what the clock was set by in between
    private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(2);

    public static ProcessIdentity Current { get; } = Of(Environment.ProcessId);

    public bool IsRunning
    {
        get
        {
            using var process = Find();

            return process is not null;
        }
    }

    public static ProcessIdentity Of(int id)
    {
        using var process = Process.GetProcessById(id);

        return new ProcessIdentity(id, process.StartTime);
    }

    /// <summary>Ends the process and all it started, if it still runs.</summary>
    public void Kill()
    {
        using var process = Find();

        try
        {
            process?.Kill(entireProcessTree: true);
        }
        catch (Exception exception) when (IsGone(exception))
        {
            // It ended by itself
        }
    }

    private Process? Find()
    {
        Process? process = null;

        try
        {
            process = Process.GetProcessById(Id);
            if ((process.StartTime - StartedAt).Duration() < Tolerance) return process;
        }
        catch (Exception exception) when (exception is ArgumentException || IsGone(exception))
        {
            // Nothing has this id, or it ended just now
        }

        process?.Dispose();
        return null;
    }

    private static bool IsGone(Exception exception) =>
        exception is InvalidOperationException or Win32Exception or AggregateException;
}
