using Flint.Features.Content.Documents;

namespace Flint.Tests.Features.Content.Documents.Support;

// Stands in for the process; only read by the shell, since a file just written can't start while others fork
public sealed class ReaderScript : IDisposable
{
    private readonly string _path = Path.GetTempFileName();

    public ReaderScript(string script) => File.WriteAllText(_path, script);

    public DocumentRuntime Runtime => new("/bin/sh", _path);

    public void Dispose() => File.Delete(_path);
}
