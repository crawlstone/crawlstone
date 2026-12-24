using System.Text.Encodings.Web;
using System.Text.Json;

namespace Crawlstone.Engine.Features.Content.Documents;

public static class DocumentJson
{
    // Nobody but the other process reads it, so text stays as it is and an answer as short as its text
    public static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
}
