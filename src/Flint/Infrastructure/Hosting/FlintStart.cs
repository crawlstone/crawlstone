using Flint.Infrastructure.Telemetry;
using JasperFx;
using JasperFx.CommandLine;

namespace Flint.Infrastructure.Hosting;

/// <summary>Runs Flint, and says why when it can't start, as the last line of the log.</summary>
public static partial class FlintStart
{
    private const int Failed = 1;

    public static async Task<int> RunAsync(string[] args, Func<string[], WebApplication> build)
    {
        // The tests start the host themselves and want its exceptions
        if (JasperFxEnvironment.AutoStartHost) return await build(args).RunJasperFxCommands(args);

        try
        {
            return await RunAsync(build(args), args);
        }
        catch (Exception exception) when (exception is not HostAbortedException)
        {
            Tell(exception);
            return Failed;
        }
    }

    // The commands of JasperFx, such as `db-patch`, look for more of them first, which they tell in plain text
    private static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        if (args.Length > 0) return await app.RunJasperFxCommands(args);

        await app.RunAsync();
        return 0;
    }

    // The host's own loggers are gone, or were never made
    private static void Tell(Exception exception)
    {
        using var loggers = LoggerFactory.Create(logging => logging.AddFlintConsole(IsProduction()));
        LogNotStarted(loggers.CreateLogger(typeof(FlintStart)), StartFailure.ReasonOf(exception), exception);
    }

    private static bool IsProduction() =>
        Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") is null or "" or "Production";

    [LoggerMessage(Level = LogLevel.Critical, Message = "Flint did not start. {Reason}")]
    private static partial void LogNotStarted(ILogger logger, string reason, Exception exception);
}
