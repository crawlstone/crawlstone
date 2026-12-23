using System.Reflection;

namespace Crawlstone.Features.Status;

public sealed class AppVersion
{
    public string Value { get; } = typeof(AppVersion).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
        .InformationalVersion;
}
