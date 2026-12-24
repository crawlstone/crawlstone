using Crawlstone.Engine.Features.Content.Documents;

namespace Crawlstone.Engine.Tests.Features.Content.Documents.Support;

// Stands in for the process; only read by the shell, since a file just written can't start while others fork
public sealed class ReaderScript : IDisposable
{
    private readonly string _path = Path.GetTempFileName();

    public ReaderScript(string script) => File.WriteAllText(_path, script);

    public DocumentRuntime Runtime => new("/bin/sh", _path);

    // What the script wrote to `$0.out`, line by line
    public string[] Output => File.ReadAllLines(OutputPath);

    private string OutputPath => $"{_path}.out";

    public void Dispose()
    {
        File.Delete(_path);
        File.Delete(OutputPath);
    }
}
