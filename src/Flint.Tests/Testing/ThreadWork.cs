using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

namespace Flint.Tests.Testing;

// The processor time a thread took, whatever else the machine does meanwhile; elapsed time grows with its load
public static class ThreadWork
{
    // CLOCK_THREAD_CPUTIME_ID
    private const int OfThread = 3;

    private static readonly TimeSpan BetweenLooks = TimeSpan.FromMilliseconds(20);

    public static TimeSpan Of(Action work)
    {
        var before = Read(OfThread);
        work();

        return Read(OfThread) - before;
    }

    // What the work returns or throws, on a thread of its own; one that works on past the limit is left behind
    public static T Within<T>(TimeSpan limit, Func<T> work)
    {
        T result = default!;
        ExceptionDispatchInfo? failure = null;
        using var started = new ManualResetEventSlim();
        var clock = 0;

        var thread = new Thread(() =>
        {
            clock = ClockOf(GetThreadId());
            started.Set();

            try
            {
                result = work();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        })
        {
            IsBackground = true
        };

        thread.Start();
        started.Wait();

        while (!thread.Join(BetweenLooks))
        {
            if (TryRead(clock, out var worked) && worked > limit)
                throw new TimeoutException($"The work was not done after {limit.TotalSeconds} seconds of processor time");
        }

        failure?.Throw();
        return result;
    }

    private static TimeSpan Read(int clock) =>
        TryRead(clock, out var time)
            ? time
            : throw new PlatformNotSupportedException();

    // False for a thread that has just ended
    private static bool TryRead(int clock, out TimeSpan worked)
    {
        var isRead = ReadClock(clock, out var time) == 0;
        worked = TimeSpan.FromSeconds(time.Seconds) + TimeSpan.FromMicroseconds(time.Nanoseconds / 1_000d);

        return isRead;
    }

    // As Linux numbers the processor clock of one thread: MAKE_THREAD_CPUCLOCK with CPUCLOCK_SCHED
    private static int ClockOf(int thread) => (~thread << 3) | 6;

    [DllImport("libc", EntryPoint = "clock_gettime")]
    private static extern int ReadClock(int clock, out ClockTime time);

    [DllImport("libc", EntryPoint = "gettid")]
    private static extern int GetThreadId();
}
