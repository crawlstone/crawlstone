using System.Text.Json;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Search.Support;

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

    // A hit found by each of the engines, and those that failed beside them
    public static RequestDelegate SearXngFoundBy(string[] engines, params string[] failedEngines) =>
        Json(new
        {
            results = new[] { new { url = "https://a.example/", title = "Titel", engine = engines[0], engines } },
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
