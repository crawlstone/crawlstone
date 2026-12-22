using Microsoft.Extensions.Logging.Console;

namespace Flint.Infrastructure.Telemetry;

public static class ConsoleLogging
{
    extension(ILoggingBuilder logging)
    {
        /// <summary>One line of JSON for each message in production, plain text elsewhere.</summary>
        public ILoggingBuilder AddFlintConsole(bool isProduction) =>
            isProduction
                ? logging.AddJsonConsole(Describe)
                : logging.AddConsole();
    }

    // Without scopes, which hold the path of the request and with it the token of a file
    private static void Describe(JsonConsoleFormatterOptions logs)
    {
        logs.IncludeScopes = false;
        logs.UseUtcTimestamp = true;
        logs.TimestampFormat = "O";
    }
}
