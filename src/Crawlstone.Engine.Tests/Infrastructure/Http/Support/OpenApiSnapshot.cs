using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Crawlstone.Engine.Tests.Infrastructure.Http.Support;

// The reviewed description of the native API. A run with ACCEPT_SNAPSHOTS=1 takes over what the app says now
public static class OpenApiSnapshot
{
    private const string AcceptVariable = "ACCEPT_SNAPSHOTS";

    private const string Folder = "src/Crawlstone.Engine.Tests/Infrastructure/Http/Support";

    private static readonly JsonSerializerOptions Readable = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static async Task VerifyAsync(string document, CancellationToken cancellationToken)
    {
        var path = Path.Combine(Repository.Directory, Folder, "openapi.v1.json");
        var current = $"{JsonNode.Parse(document)!.ToJsonString(Readable)}\n";

        if (Environment.GetEnvironmentVariable(AcceptVariable) is "1")
            await File.WriteAllTextAsync(path, current, cancellationToken);

        var reviewed = await File.ReadAllTextAsync(path, cancellationToken);
        current.Should().Be(reviewed, "a change of the contract is reviewed: run with {0}=1 and read the diff", AcceptVariable);
    }
}
