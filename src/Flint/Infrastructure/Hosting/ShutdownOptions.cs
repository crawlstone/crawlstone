namespace Flint.Infrastructure.Hosting;

// How long a stopping host lets the requests and messages under way go on
public sealed class ShutdownOptions
{
    public const string Section = "Flint:Shutdown";

    public TimeSpan GracePeriod { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>What was cut off at the end of the grace period gets this long to clean up behind itself.</summary>
    public static TimeSpan Unwinding { get; } = TimeSpan.FromSeconds(5);

    // For what stops after the work: Chrome, the last webhooks, the logs
    private static readonly TimeSpan Rest = TimeSpan.FromSeconds(7);

    /// <summary>The longest a stop may take, which `stop_grace_period` of the container has to exceed.</summary>
    public TimeSpan Limit => GracePeriod + Unwinding + Rest;
}
