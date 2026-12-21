namespace Flint.Infrastructure.Hosting;

// How long a stopping host waits for running work: hosted services, Wolverine's drain and in-flight messages
public sealed class ShutdownOptions
{
    public const string Section = "Flint:Shutdown";

    public TimeSpan GracePeriod { get; init; } = TimeSpan.FromSeconds(30);
}
