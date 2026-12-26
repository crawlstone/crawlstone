namespace Crawlstone.Engine.Infrastructure.Telemetry;

/// <summary>
/// Checks the log levels at start, since .NET's own error names neither the setting nor a valid word.
/// </summary>
public static class LogLevels
{
    private const string Section = "Logging:LogLevel";

    public static void Check(IConfiguration configuration)
    {
        foreach (var category in configuration.GetSection(Section).GetChildren())
        {
            var isLevel = string.IsNullOrEmpty(category.Value)
                || Enum.TryParse<LogLevel>(category.Value, ignoreCase: true, out _);

            if (isLevel) continue;

            var levels = string.Join(", ", Enum.GetNames<LogLevel>());
            throw new InvalidOperationException(
                $"{Section}:{category.Key} is `{category.Value}`. Write one of {levels}");
        }
    }
}
