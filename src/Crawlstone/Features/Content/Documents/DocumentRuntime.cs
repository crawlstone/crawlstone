using System.Runtime.InteropServices;

namespace Crawlstone.Features.Content.Documents;

/// <summary>What a document is read with: the `dotnet` that is started and the assembly it runs.</summary>
public sealed record DocumentRuntime(string Host, string App)
{
    // The one the app runs on, whether it was started by `dotnet` or by an executable of its own
    public static readonly DocumentRuntime Current = new(
        Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet")),
        Path.Combine(AppContext.BaseDirectory, "Crawlstone.dll"));
}
