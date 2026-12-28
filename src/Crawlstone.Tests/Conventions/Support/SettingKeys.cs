using System.Reflection;
using System.Text.RegularExpressions;
using Crawlstone.Engine;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Security.SignIn;

namespace Crawlstone.Tests.Conventions.Support;

// The settings of the code, and the variables that .env.example names for them
public static partial class SettingKeys
{
    // What docker compose, .NET, OpenTelemetry and Chrome read
    private static readonly string[] OthersNames = ["SEARXNG_SECRET", "SEARXNG_PORT", "CHROME_PATH"];

    private static readonly string[] OthersPrefixes = ["POSTGRES_", "CRAWLSTONE_", "ASPNETCORE_", "OTEL_", "Logging__"];

    // Those that no options class binds
    private static readonly string[] ReadByHand =
    [
        "Browser:Sandbox",
        ShutdownOptions.GracePeriodKey,
        SignInModes.DevelopmentSwitch,
        SignInModes.IgnoreStoredSwitch,
        PersistenceConfiguration.ConnectionStringKey
    ];

    public static IReadOnlyList<string> All { get; } =
    [
        .. new[] { typeof(EngineConfiguration).Assembly, typeof(SignInModes).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .SelectMany(KeysOf)
            .Concat(ReadByHand)
    ];

    public static IReadOnlySet<string> Sections { get; } =
        All.Select(SectionOf).ToHashSet(StringComparer.OrdinalIgnoreCase);

    // By variable, with the key it sets
    public static IReadOnlyDictionary<string, string> Documented { get; } =
        File.ReadLines(Path.Combine(Repository.Directory, ".env.example"))
            .Select(line => Variable().Match(line))
            .Where(match => match.Success)
            .Select(match => match.Groups["name"].Value)
            .Except(OthersNames)
            .Where(name => !OthersPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToDictionary(name => name, EnvironmentNames.KeyOf);

    // Whether a variable belongs to a section of Crawlstone, in either form
    public static bool IsSetting(string variable) => Sections.Contains(SectionOf(EnvironmentNames.KeyOf(variable)));

    // A list and its entries have the key of the setting in front
    public static bool Sets(string documented, string key) =>
        $"{documented}:".StartsWith($"{key}:", StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<string> KeysOf(Type type) =>
        type.GetField("Section", BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() is string section
            ? type
                .GetProperties()
                .Where(property => property.SetMethod is { IsPublic: true })
                .Select(property => $"{section}:{property.Name}")
            : [];

    private static string SectionOf(string key) => key.Split(':')[0];

    [GeneratedRegex(@"^(# )?(?<name>[A-Za-z]\w*)=")]
    private static partial Regex Variable();
}
