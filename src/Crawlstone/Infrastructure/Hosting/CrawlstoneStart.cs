using Crawlstone.Infrastructure.Telemetry;
using JasperFx;
using JasperFx.CommandLine;

namespace Crawlstone.Infrastructure.Hosting;

/// <summary>Runs Crawlstone, and says why when it can't start, in one line of the log.</summary>
public static partial class CrawlstoneStart
{
    private const int Failed = 1;

    public static Task<int> RunAsync(string[] args, Func<string[], WebApplication> build)
    {
        // The tests start the host themselves and want its exceptions
        if (JasperFxEnvironment.AutoStartHost) return build(args).RunJasperFxCommands(args);

        return IsCommand(args)
            ? RunCommandAsync(args, build)
            : RunHostAsync(() => build(args), logging => logging.AddCrawlstoneConsole(IsProduction()));
    }

    /// <summary>A command is a word and comes first; switches alone, `--seed-demo=true`, are settings.</summary>
    public static bool IsCommand(string[] args) =>
        args.Length > 0 && !args[0].StartsWith("--", StringComparison.Ordinal);

    // Such as `db-patch`: JasperFx looks for its commands first, which it tells in plain text, and tells their failures
    private static async Task<int> RunCommandAsync(string[] args, Func<string[], WebApplication> build) =>
        await build(args).RunJasperFxCommands(args);

    /// <summary>Until the host is stopped. A failure has loggers of its own: the host's may never exist.</summary>
    public static async Task<int> RunHostAsync(Func<WebApplication> build, Action<ILoggingBuilder> configureLogs)
    {
        WebApplication? app = null;

        try
        {
            app = build();
            await app.StartAsync();
        }
        catch (Exception exception) when (exception is not HostAbortedException)
        {
            // First, so that what the host still logs comes before the reason
            if (app is not null) await app.DisposeAsync();
            Tell(configureLogs, logger => LogNotStarted(logger, StartFailure.ReasonOf(exception), exception));

            return Failed;
        }

        return await WaitAsync(app, configureLogs);
    }

    private static async Task<int> WaitAsync(WebApplication app, Action<ILoggingBuilder> configureLogs)
    {
        try
        {
            await using (app)
            {
                await app.WaitForShutdownAsync();
            }

            return 0;
        }
        catch (Exception exception)
        {
            Tell(configureLogs, logger => LogEnded(logger, exception));
            return Failed;
        }
    }

    private static void Tell(Action<ILoggingBuilder> configureLogs, Action<ILogger> tell)
    {
        using var loggers = LoggerFactory.Create(configureLogs);
        tell(loggers.CreateLogger(typeof(CrawlstoneStart)));
    }

    private static bool IsProduction() =>
        Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") is null or "" or "Production";

    [LoggerMessage(Level = LogLevel.Critical, Message = "Crawlstone did not start. {Reason}")]
    private static partial void LogNotStarted(ILogger logger, string reason, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Crawlstone stopped, and something failed on the way")]
    private static partial void LogEnded(ILogger logger, Exception exception);
}
