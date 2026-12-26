using System.Reflection;
using System.Runtime.InteropServices;

namespace Crawlstone.Engine.Features.Content.Documents;

/// <summary>
/// What a document is read with.
/// </summary>
/// <param name="Host">Path of the <c>dotnet</c> that is started.</param>
/// <param name="App">Path of the assembly it runs.</param>
public sealed record DocumentRuntime(string Host, string App)
{
    /// <summary>
    /// The runtime of this app, with <c>dotnet</c> even when an executable of its own started it.
    /// </summary>
    public static readonly DocumentRuntime Current = new(
        Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet")),
        Assembly.GetEntryAssembly()!.Location);
}
