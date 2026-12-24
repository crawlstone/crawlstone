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

    // A model that was not sent the page has nothing to say about it
    public static RequestDelegate AnswerTo(string page, string text) =>
        async context =>
        {
            using var reader = new StreamReader(context.Request.Body);
            var prompt = await reader.ReadToEndAsync(context.RequestAborted);

            if (prompt.Contains(page, StringComparison.Ordinal))
                await Answer(text)(context);
            else
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
        };
}
