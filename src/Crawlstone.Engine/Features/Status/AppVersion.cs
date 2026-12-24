using System.Reflection;

namespace Crawlstone.Engine.Features.Status;

public sealed class AppVersion
{
    public string Value { get; } = typeof(AppVersion).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
        .InformationalVersion;
}
