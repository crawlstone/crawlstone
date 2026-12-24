using System.Reflection;
using System.Runtime.InteropServices;

namespace Crawlstone.Engine.Features.Content.Documents;

/// <summary>What a document is read with: the `dotnet` that is started and the assembly it runs.</summary>
public sealed record DocumentRuntime(string Host, string App)
{
    // The app itself, whichever host that is, and `dotnet` even where it was started by an executable of its own
    public static readonly DocumentRuntime Current = new(
        Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet")),
        Assembly.GetEntryAssembly()!.Location);
}
