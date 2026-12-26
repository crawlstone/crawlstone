using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration.EnvironmentVariables;

namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// Short names of settings in the environment, such as <c>BROWSER_MAX_PAGES</c> for <c>Browser:MaxPages</c>.
/// </summary>
public static partial class EnvironmentNames
{
    /// <summary>
    /// Reads the short names too, below .NET's own form <c>Browser__MaxPages</c>, which wins over them.
    /// </summary>
    public static WebApplicationBuilder AddEnvironmentNames(this WebApplicationBuilder builder)
    {
        var sources = ((IConfigurationBuilder)builder.Configuration).Sources;
        var standard = sources
            .OfType<EnvironmentVariablesConfigurationSource>()
            .LastOrDefault(source => string.IsNullOrEmpty(source.Prefix));

        // A test host reads no environment
        if (standard is null) return builder;

        var shortNames = new EnvironmentVariablesConfigurationSource
        {
            VariableNameTransformation = KeyOf
        };

        sources.Insert(sources.IndexOf(standard), shortNames);
        return builder;
    }

    /// <summary>
    /// The configuration key of a variable: the section ends at the first underscore, a number of its own is an index.
    /// </summary>
    public static string KeyOf(string variable)
    {
        var isShort = !variable.Contains("__", StringComparison.Ordinal);
        if (!isShort || variable.Split('_', 2) is not [var section, var setting])
            return EnvironmentVariablesConfigurationSource.DefaultTransformation(variable);

        // Configuration ignores case, so MAXPAGES is MaxPages
        var name = Index().Replace(setting, ":$1:").Replace("_", "", StringComparison.Ordinal).TrimEnd(':');
        return $"{section}:{name}";
    }

    [GeneratedRegex(@"_(\d+)(_|$)")]
    private static partial Regex Index();
}
