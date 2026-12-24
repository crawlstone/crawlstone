using System.Runtime.InteropServices;

namespace Crawlstone.Engine.Tests.Testing;

// `struct timespec` of Linux on 64 bits
[StructLayout(LayoutKind.Sequential)]
public readonly struct ClockTime
{
    public readonly long Seconds;

    public readonly long Nanoseconds;
}
