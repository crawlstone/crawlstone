using System.Text.Encodings.Web;
using System.Text.Json;

namespace Crawlstone.Engine.Features.Content.Documents;

public static class DocumentJson
{
    /// <summary>
    /// Keeps text unescaped, so an answer is as short as its text.
    /// Only the other process reads it; never use it for what a browser sees.
    /// </summary>
    public static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
}
