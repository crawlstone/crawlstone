using Crawlstone.Engine.Infrastructure.Http;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Infrastructure.Shutdown;

/// <summary>
/// Warns at start of what is no mistake for sure, but mostly one.
/// </summary>
public sealed partial class OperatorHints(
    IHostEnvironment environment, IOptions<TrustedProxyOptions> proxies, ILogger<OperatorHints> logger) : IHostedService
{
    // .NET counts three quarters of the container's limit, so this is what `4g` leaves
    private const long LeastMemory = 3L * 1024 * 1024 * 1024;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (environment.IsDevelopment()) return Task.CompletedTask;

        if (!proxies.Value.TrustsAnyProxy) LogNoProxy($"{TrustedProxyOptions.Section}:TrustedNetworks:0");
        if (IsShort(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes)) LogLittleMemory();

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Whether the memory in bytes is too little for the pages Chrome opens.
    /// </summary>
    public static bool IsShort(long memory) => memory < LeastMemory * 9 / 10;

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "{Setting} is not set, so Crawlstone takes every request for plain http. Behind a proxy such as "
            + "Traefik nobody can sign in until it names the proxy's network")]
    private partial void LogNoProxy(string setting);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Crawlstone has less than 4 GB of memory (CRAWLSTONE_MEMORY), "
            + "which a few pages in Chrome can use up")]
    private partial void LogLittleMemory();
}
