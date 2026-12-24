using System.Text.Json;
using Crawlstone.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Tests.Features.Extraction.Support;

// What a model provider answers on the test site
internal static class ModelSite
{
    public const string ChatPath = "/v1/chat/completions";

    public static RequestDelegate Answer(string text) => SiteAnswers.Text(
        JsonSerializer.Serialize(new
        {
            id = "chat-1",
            created = 1,
            model = "any",
            @object = "chat.completion",
            choices = new[] { new { index = 0, finish_reason = "stop", message = new { role = "assistant", content = text } } }
        }),
        "application/json");
}
