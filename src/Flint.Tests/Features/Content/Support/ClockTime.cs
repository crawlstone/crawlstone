using System.Runtime.InteropServices;

namespace Flint.Tests.Features.Content.Support;

// `struct timespec` of Linux on 64 bits
[StructLayout(LayoutKind.Sequential)]
public readonly struct ClockTime
{
    public readonly long Seconds;

    public readonly long Nanoseconds;
}
