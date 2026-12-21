using System.Reflection;

namespace Flint.Features.Status;

public sealed class AppVersion
{
    public string Value { get; } = typeof(AppVersion).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
        .InformationalVersion;
}
