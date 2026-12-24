using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Features.Searching.Support;

// Hand-written answers in the shapes of the providers
public static class ProviderAnswers
{
    public static object SearXngHit(string url, string title = "Titel", string content = "Text") =>
        new { url, title, content };

    public static RequestDelegate SearXng(params object[] results) => Json(new { results });

    public static RequestDelegate SearXngWithout(params string[] failedEngines) =>
        Json(new
        {
            results = Array.Empty<object>(),
            unresponsive_engines = failedEngines.Select(engine => new[] { engine, "CAPTCHA" })
        });

    public static RequestDelegate BraveWeb(params string[] urls) =>
        Json(new
        {
            type = "search",
            web = new { results = urls.Select(url => new { url, title = "Brave", description = "Text" }) }
        });

    public static RequestDelegate Json(object answer, int status = 200) =>
        SiteAnswers.Text(JsonSerializer.Serialize(answer), "application/json", status);
}
