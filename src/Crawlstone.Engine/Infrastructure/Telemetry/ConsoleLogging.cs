using Microsoft.Extensions.Logging.Console;

namespace Crawlstone.Engine.Infrastructure.Telemetry;

public static class ConsoleLogging
{
    /// <summary>
    /// Writes one line of JSON for each log message in production, plain text elsewhere.
    /// </summary>
    public static ILoggingBuilder AddCrawlstoneConsole(this ILoggingBuilder logging, bool isProduction) =>
        isProduction
            ? logging.AddJsonConsole(Describe)
            : logging.AddConsole();

    // Without scopes, which hold the path of the request and with it the token of a file
    private static void Describe(JsonConsoleFormatterOptions logs)
    {
        logs.IncludeScopes = false;
        logs.UseUtcTimestamp = true;
        logs.TimestampFormat = "O";
    }
}
