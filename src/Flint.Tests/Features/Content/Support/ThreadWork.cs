using System.Runtime.InteropServices;

namespace Flint.Tests.Features.Content.Support;

// The processor time this thread took, whatever else the machine does meanwhile; elapsed time grows with its load
public static class ThreadWork
{
    // CLOCK_THREAD_CPUTIME_ID
    private const int OfThread = 3;

    public static TimeSpan Of(Action work)
    {
        var before = Now();
        work();

        return Now() - before;
    }

    private static TimeSpan Now()
    {
        if (ReadClock(OfThread, out var time) != 0) throw new PlatformNotSupportedException();

        return TimeSpan.FromSeconds(time.Seconds) + TimeSpan.FromMicroseconds(time.Nanoseconds / 1_000d);
    }

    [DllImport("libc", EntryPoint = "clock_gettime")]
    private static extern int ReadClock(int clock, out ClockTime time);
}
